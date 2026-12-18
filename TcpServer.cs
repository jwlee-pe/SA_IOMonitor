using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using Lid.GemsConverter;
using Lid.Iom;
using Lid.SharedMemory;

namespace IOMonitor
{
	// TCP 모드 관리 (LAN A, 호스트 'M')
	//  - 모듈마다 TcpLink 1개, 관리 쓰레드(10ms)에서 모듈별 상태 진행
	//    끊김 → MODINF → TSYNC → DB → UNSOL → RUN
	//  - RUN : 시험 버튼 플래그 요청 우선, 없으면 덤프 주기마다 모듈 종류별 덤프 요청
	//  - 응답 IIN : TIMEREQ → TSYNC, DBREQ → DB, UNSOL 비트 꺼짐 → UNSOL, NACK 17 → DB
	//  - 응답 시간 초과 1초 → 같은 단계를 새 FCS로 다시 요청, 3회 연속 실패 시 연결 끊고 재접속
	public class TcpServer
	{
		public const int ResponseTimeoutMs = 1000;
		public const int MaxFails = 3;
		public const int NackRetryMs = 1000;
		public const int NACK_DB_NOT_RECEIVED = 17;

		public enum State { Disconnected, ModInf, TSync, Db, Unsol, Run }

		private class Session
		{
			public NetModule Cfg;
			public DeviceInf Dinf;
			public TcpLink Link;
			public State St = State.Disconnected;
			public long NextDumpTs;
			public long HoldUntil;			// NACK 후 다시 보낼 때까지 대기
			public int Fails;				// 연속 응답 시간 초과 횟수
		}

		private readonly NetConfig cfg;
		private readonly DeviceInf[] devinf;
		private readonly Form1 mf;
		private readonly Func<int, IPEndPoint> remoteOf;	// 시험용 접속 주소 (null이면 192.168.100.(100+id):9500)
		private readonly List<Session> sessions = new List<Session>();
		private Thread thread;
		private volatile bool stopping;

		public TcpServer(NetConfig cfg, DeviceInf[] devinf, Form1 mf, Func<int, IPEndPoint> remoteOf = null)
		{
			this.cfg = cfg;
			this.devinf = devinf;
			this.mf = mf;
			this.remoteOf = remoteOf;
		}

		public void Start()
		{
			if (thread != null)
				return;
			stopping = false;
			sessions.Clear();
			foreach (var m in cfg.Modules.Where(x => x.Use))
			{
				DeviceInf d = FindDeviceInf(m.Id);
				if (d == null)
				{
					Log(String.Format("모듈 {0} : 장치 정보 없음, 제외", m.Id));
					continue;
				}
				var s = new Session { Cfg = m, Dinf = d, Link = (remoteOf == null) ? new TcpLink(m.Id, Log) : new TcpLink(m.Id, remoteOf(m.Id), Log) };
				sessions.Add(s);
			}
			foreach (var s in sessions)
				s.Link.Start();

			thread = new Thread(Run);
			thread.IsBackground = true;
			thread.Name = "TcpServer";
			thread.Start();
		}

		// wait = false : 프로그램 종료 시 (연결만 닫고 쓰레드 종료를 기다리지 않음)
		// wait = true 는 UI 쓰레드에서 부르지 말 것 (LogMsg/Update*가 Invoke를 쓰므로 교착)
		public void Stop(bool wait)
		{
			stopping = true;
			if (!wait)
			{
				foreach (var s in sessions)
					s.Link.Stop(false);
				return;
			}
			if (thread != null)
			{
				thread.Join(3000);
				thread = null;
			}
			// 링크 종료는 병렬로 (각각 최대 3초)
			var stops = sessions.Select(s => new Thread(() => s.Link.Stop(true))).ToList();
			foreach (var t in stops) t.Start();
			foreach (var t in stops) t.Join();
		}

		// ---------------------------------------------------------------

		private DeviceInf FindDeviceInf(int id)
		{
			for (int i = 0; i < devinf.Length; i++)
			{
				if (devinf[i].set.addr == id)
					return devinf[i];
			}
			return null;
		}

		private static long NowMs()
		{
			return DateTimeOffset.Now.ToUnixTimeMilliseconds();
		}

		private static DateTime FromUnixMilliseconds(long unixMs)
		{
			DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			return epoch.AddMilliseconds(unixMs).ToLocalTime();
		}

		// 화면/로그 호출은 종료 중 예외가 날 수 있으므로 보호한다
		private void Log(string s)
		{
			try { mf.LogMsg(s); } catch { }
		}

		private void Safe(Action a)
		{
			try { a(); } catch (Exception e) { Console.WriteLine("TcpServer UI 오류 : " + e.Message); }
		}

		private string ModStr(Session s)
		{
			return String.Format("addr = {0:00}, mtype={1}", s.Dinf.addr, (IO_MOD_TYPE_ENUM)s.Dinf.mtype);
		}

		private void Run()
		{
			while (!stopping)
			{
				Thread.Sleep(10);
				foreach (var s in sessions)
				{
					if (stopping)
						break;
					try
					{
						ProcessEvents(s);
						CheckTimeout(s);
						SendNext(s);
					}
					catch (Exception e)
					{
						Log(String.Format("[TCP {0:00}] 처리 오류 : {1}", s.Cfg.Id, e.Message));
					}
				}
			}
		}

		// ---------------------------------------------------------------
		// 수신 처리

		private void ProcessEvents(Session s)
		{
			TcpEvent ev;
			while (s.Link.Events.TryDequeue(out ev))
			{
				switch (ev.Type)
				{
					case TcpEventType.Connected:
						s.St = State.ModInf;
						s.Fails = 0;
						s.HoldUntil = 0;
						break;

					case TcpEventType.Disconnected:
						s.St = State.Disconnected;
						break;

					case TcpEventType.Soe:
						s.Dinf.receptionTs[0] = NowMs();
						HandleSoe(s, ev.Frame);
						CheckIin(s, ev.Frame.Iin);
						break;

					case TcpEventType.Response:
						s.Dinf.receptionTs[0] = NowMs();
						s.Fails = 0;
						HandleResponse(s, ev.ReqCmd, ev.Frame);
						break;
				}
			}
		}

		private void HandleSoe(Session s, TcpFrame f)
		{
			DeviceInf d = s.Dinf;
			SOE[] evtlist = d.data.SetEvent(d.set.addr, f.Data, 1);
			if (evtlist == null)
			{
				Log(String.Format("[TCP {0:00}] SOE 길이 오류 (len={1})", s.Cfg.Id, f.Data.Length));
				return;
			}
			foreach (SOE soe in evtlist)
			{
				DateTime dt = FromUnixMilliseconds(soe.timeStamp);
				Log(String.Format("SOE, channel={0:00}, state={1}, time={2}, {3}", soe.channelId, soe.state, dt.ToString("yyyy-MM-dd HH:mm:ss:fff"), soe.disposition));
			}
			d.dumpTime = DateTime.Now;
			Safe(() => mf.UpdateDI((int)MAX_DEF.DI_PNT_MAX, d.data.st, d.data.qual, d.data.ts));
		}

		// RUN 상태에서 모듈 상태 변화 감지
		private void CheckIin(Session s, int iin)
		{
			s.Dinf.iin = iin;
			if (s.St != State.Run)
				return;

			if ((iin & (int)IIN.TIMEREQ) != 0)
			{
				Log(String.Format("[TCP {0:00}] IIN 시간동기 요청 (0x{1:X2})", s.Cfg.Id, iin));
				s.St = State.TSync;
			}
			else if ((iin & (int)IIN.DBREQ) != 0)
			{
				Log(String.Format("[TCP {0:00}] IIN DB 요청 (0x{1:X2})", s.Cfg.Id, iin));
				s.St = State.Db;
			}
			else if ((iin & (int)IIN.UNSOL) == 0)
			{
				Log(String.Format("[TCP {0:00}] IIN UNSOL 꺼짐 (0x{1:X2}), 모듈 재기동으로 판단", s.Cfg.Id, iin));
				s.Link.ResetSoeFcs();
				s.St = State.Unsol;
			}
		}

		private void HandleResponse(Session s, int reqCmd, TcpFrame f)
		{
			DeviceInf d = s.Dinf;
			int iin = f.Iin;

			if (f.Cmd == (int)OPCODE.NACK)
			{
				int code = (f.Data.Length > 1) ? f.Data[1] : -1;
				d.nack_code = code;
				Log(String.Format("--> NACK, opcode={0}, code={1}, {2}", (OPCODE)reqCmd, code, ModStr(s)));
				if (code == NACK_DB_NOT_RECEIVED)
				{
					s.St = State.Db;
				}
				else if (s.St != State.Run)
				{
					s.HoldUntil = NowMs() + NackRetryMs;	// 초기 절차 중 NACK : 잠시 후 같은 단계 재시도
				}
				d.iin = iin;
				return;
			}

			bool initStep = (s.St != State.Run);

			if (f.Cmd == (int)OPCODE.ACK)
			{
				d.nack_code = 0;
				switch (reqCmd)
				{
					case (int)OPCODE.TIMESYNCH:
						d.last_tsync = DateTimeOffset.Now.ToUnixTimeSeconds();
						Log(String.Format("--> ACK for time synch, {0}", ModStr(s)));
						if (s.St == State.TSync) s.St = State.Db;
						break;
					case (int)OPCODE.DB_DOWNLOAD:
						Log(String.Format("--> ACK for download db, {0}", ModStr(s)));
						if (s.St == State.Db) s.St = State.Unsol;
						break;
					case (int)OPCODE.UNSOL_CTL:
						Log(String.Format("--> ACK for unsol enable, {0}", ModStr(s)));
						if (s.St == State.Unsol)
						{
							s.St = State.Run;
							s.NextDumpTs = 0;		// 바로 첫 덤프
							Log(String.Format("[TCP {0:00}] 초기 절차 완료, 덤프 주기 {1}ms", s.Cfg.Id, s.Cfg.DumpMs));
						}
						break;
					default:
						Log(String.Format("--> ACK for {0}, {1}", (OPCODE)reqCmd, ModStr(s)));
						break;
				}
				d.iin = iin;
				if (!initStep) CheckIin(s, iin);
				return;
			}

			if (f.Cmd == (int)OPCODE.GET_MODINF)
			{
				if (f.Data.Length >= 3)
				{
					int mtype = f.Data[1], stype = f.Data[2];
					d.real_type = d.mtype = mtype;
					d.real_subtype = stype;
					d.SetModInF(f.Data, 1);
					Log(String.Format("==> Recv Module Info, id={0}, type={1}, subtype={2}", s.Cfg.Id, mtype, stype));
				}
				d.mod_probe = false;
				if (s.St == State.ModInf) s.St = State.TSync;
				d.iin = iin;
				if (!initStep) CheckIin(s, iin);
				return;
			}

			HandleDump(s, f);
			if (!initStep) CheckIin(s, iin);
		}

		// 덤프 응답 해석 (UnsolServer와 같은 방식)
		private void HandleDump(Session s, TcpFrame f)
		{
			DeviceInf d = s.Dinf;
			byte[] data = f.Data;
			int os = 1, res = 0, iin = f.Iin;
			bool changed = false;
			long now = DateTime.Now.ToFileTimeUtc();
			int q = (int)IO_QUALITY.IO_Q_GOOD;

			switch ((OPCODE)f.Cmd)
			{
				case OPCODE.DI_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI;
					long dumpTs = 0;
					List<string> dumpLog = new List<string>();
					res = d.data.SetDIDump(data, os, iin, q, now, ref changed, ref dumpTs, dumpLog);
					foreach (string msg in dumpLog)
					{
						Log(String.Format("id={0}, {1} ({2})", s.Cfg.Id, msg,
							(dumpTs > 0) ? FromUnixMilliseconds(dumpTs).ToString("yyyy-MM-dd HH:mm:ss:fff") : "-"));
					}
					if (res == 0)
						Safe(() => mf.UpdateDI((int)MAX_DEF.DI_PNT_MAX, d.data.st, d.data.qual, d.data.ts));
					break;

				case OPCODE.DO_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO;
					res = d.data.SetStatus(data, os, (int)MAX_DEF.DO_PNT_MAX, q, now, ref changed);
					if (res == 0)
						Safe(() => mf.UpdateDO((int)MAX_DEF.DO_PNT_MAX, d.data.st, d.data.qual, d.data.ts));
					break;

				case OPCODE.AI_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI;
					res = d.data.SetAnalog(data, os, (int)MAX_DEF.AI_PNT_MAX, q, now);
					if (res == 0)
						Safe(() => mf.UpdateAI((int)MAX_DEF.AI_PNT_MAX, d.data.ai, d.data.qual, d.data.ts));
					break;

				case OPCODE.CT_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT;
					res = d.data.SetAnalog(data, os, (int)MAX_DEF.CT_PNT_MAX, q, now);
					if (res == 0)
						Safe(() => mf.UpdateCT((int)MAX_DEF.CT_PNT_MAX, d.data.ai, d.data.qual, d.data.ts));
					break;

				case OPCODE.PT_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT;
					res = d.data.SetAnalog(data, os, (int)MAX_DEF.PT_PNT_MAX, q, now);
					if (res == 0)
						Safe(() => mf.UpdatePT((int)MAX_DEF.PT_PNT_MAX, d.data.ai, d.data.qual, d.data.ts));
					break;

				case OPCODE.CPT_DUMP:
					d.real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT;
					res = d.data.SetAnalog(data, os, (int)MAX_DEF.CPT_PNT_MAX, q, now);
					if (res == 0)
						Safe(() => mf.UpdateCPT((int)MAX_DEF.CPT_PNT_MAX, d.data.ai, d.data.qual, d.data.ts));
					break;

				default:
					Log(String.Format("[TCP {0:00}] 처리하지 않는 응답 cmd={1} (len={2})", s.Cfg.Id, (OPCODE)f.Cmd, data.Length));
					return;
			}

			if (res != 0)
				Log(String.Format("[TCP {0:00}] {1} 길이 오류 (len={2})", s.Cfg.Id, (OPCODE)f.Cmd, data.Length));
			d.dumpTime = DateTime.Now;
		}

		// ---------------------------------------------------------------
		// 송신 처리

		private void CheckTimeout(Session s)
		{
			int cmd;
			if (!s.Link.TakeTimeout(ResponseTimeoutMs, out cmd))
				return;

			s.Fails++;
			Log(String.Format("[TCP {0:00}] 응답 없음 ({1}), {2}/{3}", s.Cfg.Id, (OPCODE)cmd, s.Fails, MaxFails));
			if (s.Fails >= MaxFails)
			{
				s.Fails = 0;
				Log(String.Format("[TCP {0:00}] 응답 없음 {1}회, 재접속", s.Cfg.Id, MaxFails));
				s.Link.Disconnect();
			}
			// 실패한 요청은 상태가 그대로이므로 다음 루프에서 새 FCS로 다시 보낸다
			// (RUN의 시험 버튼 요청은 플래그를 이미 지웠으므로 다시 보내지 않음)
		}

		private void SendNext(Session s)
		{
			if (s.St == State.Disconnected || !s.Link.Connected || s.Link.IsBusy)
				return;
			long now = NowMs();
			if (now < s.HoldUntil)
				return;

			DeviceInf d = s.Dinf;
			int cmd = -1;
			byte[] data = null;
			string msg = null;

			switch (s.St)
			{
				case State.ModInf:
					cmd = (int)OPCODE.GET_MODINF;
					msg = "<-- probe module";
					break;

				case State.TSync:
				{
					int ix = 0;
					data = new byte[8];
					GemsConverter.putInt64(data, ref ix, GemsConverter.GetUtcTimeMs());
					cmd = (int)OPCODE.TIMESYNCH;
					msg = "<-- Time synch";
					break;
				}

				case State.Db:
					cmd = (int)OPCODE.DB_DOWNLOAD;
					data = d.set.ToBuf((int)d.real_type, 0);
					msg = "<-- DB send(db_req)";
					break;

				case State.Unsol:
				{
					int ix = 0;
					data = new byte[3];
					data[ix++] = 1;
					GemsConverter.putUInt16(data, ref ix, 1000);
					cmd = (int)OPCODE.UNSOL_CTL;
					msg = "<-- Enable Unsol";
					break;
				}

				case State.Run:
					if (!PickTestRequest(d, out cmd, out data, out msg))
					{
						if (now < s.NextDumpTs)
							return;
						cmd = DumpOpcode(d.real_type);
						s.NextDumpTs = now + s.Cfg.DumpMs;
					}
					break;
			}

			if (cmd < 0)
				return;
			if (msg != null)
				Log(String.Format("{0}, {1}", msg, ModStr(s)));
			d.opcode = cmd;
			d.sendTs = now;
			s.Link.SendRequest(cmd, data);
		}

		private static int DumpOpcode(int realType)
		{
			switch ((IO_MOD_TYPE_ENUM)realType)
			{
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI: return (int)OPCODE.DI_DUMP;
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO: return (int)OPCODE.DO_DUMP;
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI: return (int)OPCODE.AI_DUMP;
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT: return (int)OPCODE.CT_DUMP;
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT: return (int)OPCODE.PT_DUMP;
				case IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT: return (int)OPCODE.CPT_DUMP;
				default: return (int)OPCODE.GET_MODINF;	// 종류를 모르면 모듈 정보 요청 (연결 유지)
			}
		}

		// 시험 버튼 플래그 (IOserver.run과 같은 순서, 같은 데이터)
		private static bool PickTestRequest(DeviceInf d, out int cmd, out byte[] data, out string msg)
		{
			cmd = -1;
			data = null;
			msg = null;
			int rt = (int)d.real_type, st = d.real_subtype;

			if (d.mod_probe)
			{
				cmd = (int)OPCODE.GET_MODINF;
				msg = "<-- probe module";
			}
			else if (d.restart_dbreq_tap)
			{
				cmd = (int)OPCODE.DB_DOWNLOAD_TAP;
				data = d.set.ToBuf(rt, 1);
				d.restart_dbreq_tap = false;
				msg = "<-- DB send(db_req)";
			}
			else if (d.multido1_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 1); d.multido1_req = false; msg = "<-- multi do request"; }
			else if (d.multido2_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 2); d.multido2_req = false; msg = "<-- multi do request"; }
			else if (d.multido3_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 3); d.multido3_req = false; msg = "<-- multi do request"; }
			else if (d.multido4_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 4); d.multido4_req = false; msg = "<-- multi do request"; }
			else if (d.multido5_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 6); d.multido5_req = false; msg = "<-- multi do request"; }
			else if (d.multidoCancel_req) { cmd = (int)OPCODE.CANCEL; data = d.set.ToBuf2(rt, st, 5); d.multidoCancel_req = false; msg = "<-- multi do request"; }
			else if (d.ctrl_req)
			{
				cmd = (int)OPCODE.DIRECT_OPERATE;
				data = d.set.ToBuf3(rt, st, 0, d.testDoPntNo, d.testDoPntVal);
				d.ctrl_req = false;
				msg = "<-- do request";
			}
			else if (d.restart_test_dbreq) { cmd = (int)OPCODE.DB_DOWNLOAD; data = d.set.ToBuf2(rt, st, 7); d.restart_test_dbreq = false; msg = "<-- DB send(db_req)"; }
			else if (d.restart_test_dbreq2) { cmd = (int)OPCODE.DB_DOWNLOAD; data = d.set.ToBuf2(rt, st, 8); d.restart_test_dbreq2 = false; msg = "<-- DB send(db_req)"; }
			else if (d.restart_test_dbreq3) { cmd = (int)OPCODE.DB_DOWNLOAD; data = d.set.ToBuf2(rt, st, 11); d.restart_test_dbreq3 = false; msg = "<-- DB send(db_req)"; }
			else if (d.doOff_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 9); d.doOff_req = false; msg = "<-- DO all OFF"; }
			else if (d.doOn_req) { cmd = (int)OPCODE.DIRECT_MULTI; data = d.set.ToBuf2(rt, st, 10); d.doOn_req = false; msg = "<-- DO all ON"; }

			return cmd >= 0;
		}
	}
}

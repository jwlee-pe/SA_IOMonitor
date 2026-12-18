using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Lid.Iom;

namespace IOMonitor
{
	// TCP 프레임 : 0:dst, 1:src, 2:control(FCS), 3:cmd, 4~5:len, 6~:data
	public class TcpFrame
	{
		public const int HeaderLen = 6;

		public int Dst, Src, Fcs, Cmd;
		public byte[] Data;		// 헤더 뒤 데이터 (data[0] = IIN)
		public byte[] Raw;		// 헤더 포함 전체 프레임

		public int Iin { get { return (Data != null && Data.Length > 0) ? Data[0] : 0; } }
	}

	public enum TcpEventType
	{
		Connected,
		Disconnected,
		Response,	// 진행 중인 요청의 응답 (ReqCmd = 요청 명령)
		Soe			// 모듈이 먼저 보낸 EVENT_DUMP (ACK는 이미 보냄)
	}

	public class TcpEvent
	{
		public TcpEventType Type;
		public int ReqCmd;
		public TcpFrame Frame;
	}

	// 모듈 1개와의 TCP 연결 (IOmonitor = 클라이언트, 모듈 = 서버 9500)
	//  - 접속/재접속(3초), 수신 쓰레드에서 프레임 조립
	//  - 요청은 한 번에 1개, 매 요청마다 FCS 1 증가(0~255)
	//  - SOE(EVENT_DUMP)는 수신 즉시 ACK, 직전 SOE와 같은 FCS면 ACK만 하고 버림
	//  - 처리 결과는 Events 큐로 전달 (관리 쓰레드가 꺼내서 처리)
	public class TcpLink
	{
		public const int Port = 9500;
		public const byte HostAddr = 77;				// 'M' : LAN A LID
		public const int ReconnectMs = 3000;
		public const int ConnectTimeoutMs = 2000;
		public const int MaxDataLen = 4096;
		public const string LocalIpHint = "192.168.100.250";

		public readonly int Id;
		public readonly IPEndPoint Remote;
		public readonly ConcurrentQueue<TcpEvent> Events = new ConcurrentQueue<TcpEvent>();

		private readonly Action<string> log;
		private readonly object sendLock = new object();
		private readonly object pendLock = new object();
		private readonly ManualResetEvent stopEvent = new ManualResetEvent(false);

		private Thread thread;
		private volatile Socket sock;
		private volatile bool connected;
		private volatile bool stopping;

		private int fcs = 0;				// 다음 요청에 쓸 FCS
		private bool pending;				// 응답 대기 중인 요청
		private int pendCmd, pendFcs;
		private long pendTs;
		private int lastSoeFcs = -1;		// 직전 SOE FCS (재전송 확인용)

		private byte[] rxBuf = new byte[TcpFrame.HeaderLen + MaxDataLen];
		private int rxLen;

		public TcpLink(int id, Action<string> log) : this(id, new IPEndPoint(IPAddress.Parse(String.Format("192.168.100.{0}", 100 + id)), Port), log)
		{
		}

		public TcpLink(int id, IPEndPoint remote, Action<string> log)
		{
			Id = id;
			Remote = remote;
			this.log = log ?? (s => { });
		}

		public bool Connected { get { return connected; } }

		public bool IsBusy
		{
			get { lock (pendLock) return pending; }
		}

		public void Start()
		{
			if (thread != null)
				return;
			stopping = false;
			stopEvent.Reset();
			thread = new Thread(Run);
			thread.IsBackground = true;
			thread.Name = String.Format("TcpLink-{0}", Id);
			thread.Start();
		}

		// wait = false : 연결만 닫고 쓰레드 종료를 기다리지 않음 (프로그램 종료 시)
		public void Stop(bool wait)
		{
			if (thread == null)
				return;
			stopping = true;
			stopEvent.Set();
			CloseSocket();
			if (!wait)
				return;
			if (!thread.Join(3000))
				Log("연결 쓰레드 종료 대기 시간 초과");
			thread = null;
		}

		// 요청 송신 : 연결 안 됨 또는 응답 대기 중이면 false
		public bool SendRequest(int cmd, byte[] data)
		{
			if (!connected)
				return false;

			int f;
			lock (pendLock)
			{
				if (pending)
					return false;
				f = fcs;
				fcs = (fcs + 1) & 0xff;
				pending = true;
				pendCmd = cmd;
				pendFcs = f;
				pendTs = NowMs();
			}

			if (!Send(BuildFrame(Id, HostAddr, f, cmd, data)))
			{
				ClearPending();
				return false;
			}
			return true;
		}

		// 응답 시간 초과 확인 : 초과했으면 대기 상태를 지우고 true (요청 명령 반환)
		public bool TakeTimeout(int timeoutMs, out int cmd)
		{
			lock (pendLock)
			{
				cmd = pendCmd;
				if (!pending || NowMs() - pendTs < timeoutMs)
					return false;
				pending = false;
				return true;
			}
		}

		// 모듈 재기동 등으로 SOE FCS를 처음부터 다시 받을 때
		public void ResetSoeFcs()
		{
			lock (pendLock) lastSoeFcs = -1;
		}

		// 연결을 끊는다 (재접속은 3초 후 자동)
		public void Disconnect()
		{
			CloseSocket();
		}

		public static byte[] BuildFrame(int dst, int src, int control, int cmd, byte[] data)
		{
			int len = (data != null) ? data.Length : 0;
			byte[] buf = new byte[TcpFrame.HeaderLen + len];
			buf[0] = (byte)dst;
			buf[1] = (byte)src;
			buf[2] = (byte)control;
			buf[3] = (byte)cmd;
			buf[4] = (byte)len;
			buf[5] = (byte)(len >> 8);
			if (len > 0)
				Buffer.BlockCopy(data, 0, buf, TcpFrame.HeaderLen, len);
			return buf;
		}

		private static long NowMs()
		{
			return DateTimeOffset.Now.ToUnixTimeMilliseconds();
		}

		private void Log(string s)
		{
			log(String.Format("[TCP {0:00}] {1}", Id, s));
		}

		private void ClearPending()
		{
			lock (pendLock) pending = false;
		}

		private bool Send(byte[] buf)
		{
			Socket s = sock;
			if (s == null)
				return false;
			try
			{
				lock (sendLock)
				{
					int off = 0;
					while (off < buf.Length)
						off += s.Send(buf, off, buf.Length - off, SocketFlags.None);
				}
				return true;
			}
			catch (Exception e)
			{
				if (!stopping)
					Log("송신 오류 : " + e.Message);
				CloseSocket();
				return false;
			}
		}

		private void CloseSocket()
		{
			Socket s = sock;
			if (s == null)
				return;
			try { s.Shutdown(SocketShutdown.Both); } catch { }
			try { s.Close(); } catch { }
		}

		private Socket Connect()
		{
			var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			s.NoDelay = true;
			try
			{
				IAsyncResult ar = s.BeginConnect(Remote, null, null);
				int w = WaitHandle.WaitAny(new WaitHandle[] { ar.AsyncWaitHandle, stopEvent }, ConnectTimeoutMs);
				if (w != 0)
				{
					s.Close();		// 시간 초과 또는 중지
					return null;
				}
				s.EndConnect(ar);
				return s;
			}
			catch
			{
				try { s.Close(); } catch { }
				return null;
			}
		}

		private void Run()
		{
			bool failLogged = false;

			while (!stopping)
			{
				Socket s = Connect();
				if (s == null)
				{
					if (!failLogged && !stopping)
					{
						Log(String.Format("접속 실패 ({0}), {1}초마다 재시도", Remote, ReconnectMs / 1000));
						failLogged = true;
					}
					stopEvent.WaitOne(ReconnectMs);
					continue;
				}

				failLogged = false;
				rxLen = 0;
				ClearPending();
				sock = s;
				connected = true;
				long connTs = NowMs();
				int rxFrames = 0;
				Log(String.Format("접속 ({0} → {1})", s.LocalEndPoint, Remote));
				Events.Enqueue(new TcpEvent { Type = TcpEventType.Connected });

				string reason = ReceiveLoop(s, ref rxFrames);

				connected = false;
				sock = null;
				try { s.Close(); } catch { }
				ClearPending();
				Events.Enqueue(new TcpEvent { Type = TcpEventType.Disconnected });

				if (stopping)
				{
					Log("연결 종료 (중지)");
					break;
				}
				Log("연결 끊김 : " + reason);
				// 허용 IP가 아니면 모듈(W5500)은 접속 직후 끊는다
				if (rxFrames == 0 && NowMs() - connTs < 2000)
					Log(String.Format("접속 직후 끊김 : 시험 PC IP가 {0}인지 확인하세요", LocalIpHint));
				stopEvent.WaitOne(ReconnectMs);
			}
		}

		private string ReceiveLoop(Socket s, ref int rxFrames)
		{
			while (!stopping)
			{
				int n;
				try
				{
					n = s.Receive(rxBuf, rxLen, rxBuf.Length - rxLen, SocketFlags.None);
				}
				catch (Exception e)
				{
					return stopping ? "중지" : e.Message;
				}
				if (n <= 0)
					return "모듈이 연결을 닫음";

				rxLen += n;
				string err = ParseFrames(ref rxFrames);
				if (err != null)
					return err;
			}
			return "중지";
		}

		// 조립 버퍼에서 완성된 프레임을 꺼내 처리. 복구할 수 없는 오류면 사유 반환
		private string ParseFrames(ref int rxFrames)
		{
			int pos = 0;
			while (rxLen - pos >= TcpFrame.HeaderLen)
			{
				int dlen = rxBuf[pos + 4] | (rxBuf[pos + 5] << 8);
				if (dlen > MaxDataLen)
					return String.Format("프레임 길이 오류 (len={0})", dlen);
				int flen = TcpFrame.HeaderLen + dlen;
				if (rxLen - pos < flen)
					break;

				var f = new TcpFrame
				{
					Dst = rxBuf[pos],
					Src = rxBuf[pos + 1],
					Fcs = rxBuf[pos + 2],
					Cmd = rxBuf[pos + 3],
					Data = new byte[dlen],
					Raw = new byte[flen]
				};
				Buffer.BlockCopy(rxBuf, pos + TcpFrame.HeaderLen, f.Data, 0, dlen);
				Buffer.BlockCopy(rxBuf, pos, f.Raw, 0, flen);
				pos += flen;
				rxFrames++;
				HandleFrame(f);
			}

			if (pos > 0)
			{
				Buffer.BlockCopy(rxBuf, pos, rxBuf, 0, rxLen - pos);
				rxLen -= pos;
			}
			return null;
		}

		private void HandleFrame(TcpFrame f)
		{
			if (f.Dst != HostAddr || f.Src != Id)
			{
				Log(String.Format("주소가 다른 프레임 무시 (dst={0}, src={1}, cmd={2})", f.Dst, f.Src, f.Cmd));
				return;
			}

			if (f.Cmd == (int)OPCODE.EVENT_DUMP)
			{
				// SOE : 즉시 ACK (모듈 FCS 그대로)
				Send(BuildFrame(Id, HostAddr, f.Fcs, (int)OPCODE.ACK, null));
				bool dup;
				lock (pendLock)
				{
					dup = (f.Fcs == lastSoeFcs);
					lastSoeFcs = f.Fcs;
				}
				if (dup)
				{
					Console.WriteLine("TCP {0:00} : SOE 재전송 (fcs={1}), ACK만 보냄", Id, f.Fcs);
					return;
				}
				Events.Enqueue(new TcpEvent { Type = TcpEventType.Soe, Frame = f });
				return;
			}

			int reqCmd;
			lock (pendLock)
			{
				if (!pending || f.Fcs != pendFcs)
				{
					reqCmd = -1;
				}
				else
				{
					reqCmd = pendCmd;
				}
			}
			if (reqCmd < 0)
			{
				Log(String.Format("요청과 맞지 않는 응답 무시 (fcs={0}, cmd={1})", f.Fcs, (OPCODE)f.Cmd));
				return;
			}

			// 응답을 큐에 넣은 뒤 대기 상태를 해제 (관리 쓰레드가 응답보다 다음 요청을 먼저 보내지 않도록)
			Events.Enqueue(new TcpEvent { Type = TcpEventType.Response, ReqCmd = reqCmd, Frame = f });
			ClearPending();
		}
	}
}

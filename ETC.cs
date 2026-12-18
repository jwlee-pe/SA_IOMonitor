using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Net;
//
using Lid.SharedMemory;
using Lid.Iom;
using Lid.GemsConverter;
using Lid.Control;
//
namespace IOMonitor
{
	/// <summary>
	/// Class 정의
	/// </summary>


	#region  not use
	//public class ItemSort
	//{
	//  /// <summary>
	//  /// ListView ColumnClick 함수 내에서 클릭
	//  /// 최초 클릭시 오름차순(ASC) 정렬 됨
	//  /// </summary>
	//  /// <param name="listView">정렬할 ListView 객체</param>
	//  /// <param name="e">ColumnClick Event의 이벤트 객체</param>
	//  /// <param name="isNumber">숫자형 정렬 여부</param>
	//  public static void Sort(ListView listView, ColumnClickEventArgs e, bool isNumber)
	//  {
	//    var sorter = listView.ListViewItemSorter as ItemComparer;
	//    if (sorter == null)
	//    {
	//      sorter = new ItemComparer(e.Column);
	//      sorter.Order = SortOrder.Ascending;
	//      listView.ListViewItemSorter = sorter;
	//    }

	//    sorter.IsNumber = isNumber;
	//    if (e.Column == sorter.Column)
	//    {
	//      if (sorter.Order == SortOrder.Ascending)
	//      {
	//        sorter.Order = SortOrder.Descending;
	//      }
	//      else
	//      {
	//        sorter.Order = SortOrder.Ascending;
	//      }
	//    }
	//    else
	//    {
	//      sorter.Column = e.Column;
	//      sorter.Order = SortOrder.Ascending;
	//    }
	//    listView.Sort();
	//  }
	//}
	//public class ItemComparer : System.Collections.IComparer
	//{
	//  /// <summary>
	//  /// 정렬할 칼럼의 index
	//  /// </summary>
	//  public int Column { get; set; }

	//  /// <summary>
	//  /// 정렬 방식
	//  /// ASC, DESC
	//  /// </summary>
	//  public SortOrder Order { get; set; }

	//  /// <summary>
	//  /// 숫자형 정렬 여부
	//  /// </summary>
	//  public bool IsNumber { get; set; }

	//  public ItemComparer(int colIndex)
	//  {
	//    Column = colIndex;
	//    Order = SortOrder.None;
	//    IsNumber = false;
	//  }

	//  public int Compare(object a, object b)
	//  {
	//    int result;

	//    var itemA = a as ListViewItem;
	//    var itemB = b as ListViewItem;

	//    if (IsNumber)
	//    {
	//      result = int.Parse(itemA.SubItems[Column].Text) - int.Parse(itemB.SubItems[Column].Text);
	//    }
	//    else
	//    {
	//      result = string.Compare(itemA.SubItems[Column].Text, itemB.SubItems[Column].Text);
	//    }

	//    if (Order == SortOrder.Descending)
	//    {
	//      result *= -1;
	//    }
	//    return result;
	//  }
	//}
	#endregion
	/// <summary>
	///log 정의
	/// </summary>
	#region  logText

	public class LogText
	{
		public string logText;
		public int errortype;

	}

	public class LogTextList
	{
		public List<LogText> logtextlist = new List<LogText>();
		public void add(string log, int errortype)
		{
			LogText logt = new LogText();
			logt.logText = log;
			logt.errortype = errortype;
			this.logtextlist.Add(logt);
		}
	}
	#endregion
	/// <summary>
	///SOE 정의
	/// </summary>
	#region SOE 정의
	public class SOE
	{
		public int deviceId;
		public int channelId;
		public int state;
		public long timeStamp;
		public long receptionTs;
		public string disposition = "";   // v2.1 (2.3.3 S-6) 처리 결과 : APPLY / CORRECT / HISTORY

		public SOE(int id, int channelId, int state, Int64 ts, Int64 receptionTs)
		{
			this.deviceId = id;
			this.channelId = channelId;
			this.state = state;
			this.timeStamp = ts;
			this.receptionTs = receptionTs;
		}
	}
	public class SOEList
	{
		public List<SOE> list = new List<SOE>();

		public int Count()
		{
			return list.Count;
		}
		public void Push(SOE e)
		{
			list.Add(e);
		}
		//public void Push(int deviceId, byte[] _data, int ix)
		//{

		//  SOE soe = new SOE();
		//  soe.deviceId = deviceId;
		//  soe.channelId = _data[ix++];
		//  soe.state = _data[ix++];
		//  soe.timeStamp = GemsConverter.getUInt64(_data, ref ix);
		//  this.list.Add(soe);
		//}

		public SOE Pop()
		{
			if (list.Count == 0)
			{
				return null;
			}
			else
			{
				SOE e = list[0];
				list.RemoveAt(0);
				return e;
			}
		}
	}
	#endregion
	/// <summary>
	///명령어 정의 및 Push & Pop
	/// 큐처리
	/// </summary>
	#region Command & CommandList
	public enum CTRL_CODE
	{
		NULL = 0,
		PULSE_ON, 
		NOT_USED, 
		LATCH_ON,
		LATCH_OFF,
	}

	public class Command
	{
		public int ix;        // device index
		public int addr, seq, opcode;
		public byte[] data;
		//
		public Command(int ix, int addr, int seq, int opcode, byte[] data)
		{
			this.ix = ix;
			this.addr = addr;
			this.seq = seq;
			this.opcode = opcode;
			this.data = data;
		}
	}


    public class CommandList
	{
		public List<Command> list = new List<Command>();

		public int Count()
		{
			return list.Count;
		}


		public void Push(int ix, int addr, int seq, int opcode, byte[] data)
		{
			Command c = new Command(ix, addr, seq, opcode, data);
			list.Add(c);
		}

		public void Push(Command c)
		{
			list.Add(c);
		}
		public Command Pop()
		{
			if (list.Count == 0)
			{
				return null;
			}
			else
			{
				Command c = list[0];
				list.RemoveAt(0);
				return c;
			}
		}
	}
	#endregion
	/// <summary>
	///Device 정의 , 설정 DI,DO,AI ,
	/// DO type : DCP:1, SCP:2, Hybri:3, DCP_20:4, SCP_20:5, HYB_20:6
	/// AI type :  AI:1, PT:2, CT:3, PTCT:4
	///string eth0_net_addr = "192.168.100";
	///string eth1_net_addr = "192.168.101";
	/// </summary>
	#region Device 정의

	public class DeviceData
	{
		public byte[] st = new byte[40];
		public float[] ai = new float[40];
		public byte[] qual = new byte[40];
		public long[] ts = new long[40];

		// 프로토콜 v2.1 (2.3.3 S-4) : 접점별 마지막으로 반영한 모듈 시각(Unix epoch ms)과 반영 출처
		// SOE 와 v2.1 DI Dump 가 같은 Tlast 를 공유한다. 0 = 모듈 시각으로 반영한 적 없음
		public enum TSRC { NONE = 0, SOE, DUMP }
		public long[] tlast = new long[40];
		public TSRC[] tsrc = new TSRC[40];

		public const int DI_DUMP_LEN_V20 = 1 + 5;		// IIN + bitmap
		public const int DI_DUMP_LEN_V21 = 1 + 5 + 8;	// IIN + bitmap + Time Stamp
		//public float[] ct = new float[12]; //  3 * 4 = 12
		//public float[] pt = new float[16]; //  4 * 4 = 16
		//public float[] cpt = new float[20]; // 10 * 2 = 20


		// Qualtity 변경시 덤프한다 
		public void setQuality(int n, int Q, long ft_utc)
		{
			for (int i = 0; i < n; i++)
			{
				qual[i] = (byte)Q;
				ts[i] = ft_utc;
			}
		}


		int getPeerId()
		{
			return 1;
		}

		int getSourceId()
		{
			return 1;
		}

		int getControlData()
		{
			return 1;
		}

		int getModId()
		{
			return 1;
		}

		public byte[] GetStatusFrame(int modIx, int n, int hId, ref byte seq)
		{
			byte[] txb = new byte[1024];

			int ix = 0;
			txb[ix++] = (byte)((hId == 101) ? 102 : 101);
			txb[ix++] = (byte)hId;
			txb[ix++] = (byte)seq++;
			txb[ix++] = (byte)OPCODE.DI_DUMP;
			txb[ix++] = (byte)modIx;
			txb[ix++] = (byte)n;    //# point
			for (int i = 0; i < n; i++)
			{
				//if (i == 1)
				//{
				//	Console.WriteLine("ST : {0}, {1}, {2}", st[i], qual[i], ts[i]);
				//}
				txb[ix++] = (byte)st[i];
				txb[ix++] = (byte)qual[i];
				GemsConverter.putInt64(txb, ref ix, ts[i]);
			}

			byte[] res = new byte[ix];
			Buffer.BlockCopy(txb, 0, res, 0, ix);

			return res;
		}




		public byte[] GetEventFrame(int modIx, int n, int hId, ref byte seq)
		{
			byte[] txb = new byte[1024];

			int ix = 0;
			txb[ix++] = (byte)((hId == 101) ? 102 : 101);
			txb[ix++] = (byte)hId;
			txb[ix++] = (byte)seq++;
			txb[ix++] = (byte)OPCODE.EVENT_DUMP;
			txb[ix++] = (byte)modIx;
			txb[ix++] = (byte)n;   //# point
			ix += (n * 11);
			byte[] res = new byte[ix];
			Buffer.BlockCopy(txb, 0, res, 0, ix);
			return res;
		}

		public byte[] GetAnalogFrame(int modIx, int n, int hId, ref byte seq)
		{
			byte[] txb = new byte[1024];

			int ix = 0;
			txb[ix++] = (byte)((hId == 101) ? 102 : 101);
			txb[ix++] = (byte)hId;
			txb[ix++] = (byte)seq++;
			txb[ix++] = (byte)OPCODE.AI_DUMP;
			txb[ix++] = (byte)modIx;
			txb[ix++] = (byte)n;   //# point
			for (int i = 0; i < n; i++)
			{
				//if (modIx == 4 && i == 0)
				//            {
				//	Console.WriteLine("PUT : {0}, {1}, {2}", ai[i], qual[i], ts[i]);
				//            }
				GemsConverter.putFloat(txb, ref ix, ai[i]);
				txb[ix++] = (byte)qual[i];
				GemsConverter.putInt64(txb, ref ix, ts[i]);
			}

			byte[] res = new byte[ix];
			Buffer.BlockCopy(txb, 0, res, 0, ix);

			return res;
		}

		public int SetStatus(byte[] data, int os, int n, int _q, long _t, ref bool changed)
		{
			if ((data.Length - os) == n / 8)
			{
				ApplyStatusPcTime(data, os, n, _q, _t, ref changed);
				return 0;
			}
			else
			{
				return -1;
			}
		}

		// v2.0 이하 방식 : 비트맵을 PC 수신 시각 기준으로 반영 (값이 바뀐 접점만 시각 갱신)
		private void ApplyStatusPcTime(byte[] data, int os, int n, int _q, long _t, ref bool changed)
		{
			int ix = os, dx = 0;
			{
				for (int i = 0; i < (n / 8); i++, ix++)
				{
					for (int j = 0; j < 8; j++)
					{
						int _s = ((data[ix] & (1 << j)) == 0) ? 0 : 1;

						if (ts[dx] == 0)
						{
							st[dx] = (byte)_s;
							qual[dx] = (byte)_q;
							ts[dx] = _t;
							changed = true;
						}
						else
						{							
							if (_s != st[dx] || _q != qual[dx])
							{
								st[dx] = (byte)_s;
								qual[dx] = (byte)_q;
								ts[dx] = _t;
								changed = true;
							}
						}
						dx++;
					}
				}
			}
		}

		// DI Dump 수신 (프로토콜 v2.1, 2.3 / 2.3.3)
		//   data : IIN(1) + bitmap(5) [+ Time Stamp(8, U64 LSB first, Unix epoch ms)]
		//   os   : bitmap 시작 위치 (IIN 다음)
		//   S-1  : Length 6 → v2.0 이하 형식, PC 수신 시각 사용 / Length 14 → v2.1 형식
		//   S-2  : Time Stamp = 0 또는 IIN Bit 7 = 1 → v2.0 이하 형식과 같이 처리
		//   S-5  : Td <= Tlast → 과거 스냅숏, 반영 안 함
		//          Td >  Tlast, 값 같음 → 반영 안 함 (Tlast 유지)
		//          Td >  Tlast, 값 다름 → 상태 반영, 시각 = Td, 출처 = DUMP
		// return : 0 = 정상, -1 = 길이 오류
		public int SetDIDump(byte[] data, int os, int iin, int _q, long pcTime, ref bool changed, ref long dumpTs, List<string> log)
		{
			const int N = 40;
			dumpTs = 0;

			if (data.Length == DI_DUMP_LEN_V20)
			{
				ApplyStatusPcTime(data, os, N, _q, pcTime, ref changed);
				return 0;
			}

			if (data.Length != DI_DUMP_LEN_V21)
			{
				return -1;
			}

			int tx = os + N / 8;
			long td = GemsConverter.getInt64(data, ref tx);
			dumpTs = td;

			if (td <= 0 || (iin & (int)IIN.TIMEREQ) != 0)	// S-2 : 시각 무효
			{
				ApplyStatusPcTime(data, os, N, _q, pcTime, ref changed);
				return 0;
			}

			long tdFt = GemsConverter.UtcMsToFileTime(td);
			for (int dx = 0; dx < N; dx++)
			{
				int s = ((data[os + dx / 8] & (1 << (dx % 8))) == 0) ? 0 : 1;

				if (ts[dx] == 0)		// 최초 값 : 비교 대상 없음
				{
					st[dx] = (byte)s;
					qual[dx] = (byte)_q;
					ts[dx] = tdFt;
					tlast[dx] = td;
					tsrc[dx] = TSRC.DUMP;
					changed = true;
					continue;
				}

				if (td <= tlast[dx])	// 과거 스냅숏
				{
					if (s != st[dx] && log != null)
						log.Add(String.Format("DI Dump 과거 스냅숏 무시, ch={0}, dump={1}, cur={2}, Td={3}, Tlast={4}({5})",
							dx, s, st[dx], td, tlast[dx], tsrc[dx]));
					continue;
				}

				if (s == st[dx])		// 값 같음 : Tlast 유지
				{
					if (qual[dx] != _q)
					{
						qual[dx] = (byte)_q;
						changed = true;
					}
					continue;
				}

				// 값 다름 : DUMP 로 잠정 반영 (이후 T_soe < Td 인 SOE 가 오면 시각 정정, S-6)
				st[dx] = (byte)s;
				qual[dx] = (byte)_q;
				ts[dx] = tdFt;
				tlast[dx] = td;
				tsrc[dx] = TSRC.DUMP;
				changed = true;
				if (log != null)
					log.Add(String.Format("DI Dump 반영(잠정), ch={0}, state={1}, Td={2}", dx, s, td));
			}
			return 0;
		}

		public int SetStatus2(byte[] data, int os, int n, int Q, long ft_utc)
		{
			int ix = os;
			for (int i = 0; i < 40; i++)
			{
				int pntType = data[ix++];
				if (pntType == 1 || pntType == 2)
				{
					st[i] = data[ix++];
					qual[i] = (byte)Q;
				}
			}
			return 0;
		}


		public int SetAnalog(byte[] data, int os, int len, int Q, long ft_utc)
		{
			int ix = os;

			if ((data.Length - os) == len * 4)
			{
				for (int i = 0; i < len; i++)
				{
					qual[i] = (byte)Q;
					ts[i] = ft_utc;
					ai[i] = GemsConverter.getFloat(data, ref ix);
				}
				return 0;
			}
			else
			{
				return -1;
			}
		}

		//  public int SetCT(byte[] data, int os)
		//{
		//    int ix = os;
		//    int len = (int)MAX_DEF.CPT_PNT_MAX;

		//    if ((data.Length - os) == len * 4)
		//    {
		//      for (int i = 0; i < len; i++)
		//      {
		//        ai[i] = GemsConverter.getFloat(data, ref ix);
		//      }
		//      return 0;
		//    }
		//    else
		//    {
		//      return -1;
		//    }
		//  }

		//  public int SetPT(byte[] data, int os)
		//  {
		//    int ix = os;
		//    int len = (int)MAX_DEF.PT_PNT_MAX;

		//    if ((data.Length - os) == len * 4)
		//    {
		//      for (int i = 0; i < len; i++)
		//      {
		//        ai[i] = GemsConverter.getFloat(data, ref ix);
		//      }
		//      return 0;
		//    }
		//    else
		//    {
		//      return -1;
		//    }
		//  }

		//  public int SetCPT(byte[] data, int os)
		//  {
		//    int ix = os;
		//    int len = (int)MAX_DEF.CPT_PNT_MAX;
		//    if ((data.Length-os) == len * 4)
		//    {
		//      for (int i = 0; i < len; i++)
		//      {
		//        ai[i] = GemsConverter.getFloat(data, ref ix);
		//      }
		//      return 0;
		//    }
		//    else
		//	{
		//      return -1;
		//	}
		//  }

		public SOE[] SetEvent(int id, byte[] data, int os)
		{
			try
			{
				int ix = os;
				if (((data.Length - os) % 10) == 0)
				{
					int n = (data.Length - os) / 10;
					SOE[] list = new SOE[n];
					for (int i = 0; i < n; i++)
					{
						byte chno = data[ix++];
						byte state = data[ix++];
						Int64 _ts = GemsConverter.getInt64(data, ref ix);
						list[i] = new SOE(id, chno, state, _ts, DateTime.Now.ToFileTimeUtc());

						if (chno >= st.Length)
						{
							list[i].disposition = "INVALID_CH";
							continue;
						}

						// 상태영역 갱신 (프로토콜 v2.1, 2.3.3 S-6)
						if (tlast[chno] == 0 || _ts > tlast[chno])
						{
							// T_soe > Tlast : 반영, 출처 = SOE
							st[chno] = state;
							qual[chno] = 0;
							ts[chno] = GemsConverter.UtcMsToFileTime(_ts);
							tlast[chno] = _ts;
							tsrc[chno] = TSRC.SOE;
							list[i].disposition = "APPLY";
						}
						else if (_ts < tlast[chno] && tsrc[chno] == TSRC.DUMP && state == st[chno])
						{
							// DUMP 가 먼저 반영한 변화의 실제 시각 : 시각을 T_soe 로 정정, 출처 = SOE
							ts[chno] = GemsConverter.UtcMsToFileTime(_ts);
							tlast[chno] = _ts;
							tsrc[chno] = TSRC.SOE;
							list[i].disposition = "CORRECT";
						}
						else
						{
							// 그 밖의 과거 SOE : 이력만 기록, 현재 상태 불변
							list[i].disposition = "HISTORY";
						}
						//     // devinf의 상태도 같이 갱신한다 
						//     int byteno = chno / 8;
						//     int bitno = chno % 8;
						//     if (state == 0)
						//{
						//       st[byteno] &= (byte)~(1 << bitno);
						//}
						//     else
						//{
						//       st[byteno] |= (byte)(1 << bitno);
						//}
						Console.WriteLine("SOE : id={0}, chno={1}, state={2}, ts={3}, {4}", id, chno, state, _ts, list[i].disposition);
					}
					return list;
				}
				else
				{
					return null;
				}

			}
			catch (Exception e)
			{
				Console.WriteLine(e.ToString());
				return null;
			}
		}
	}

	public class DeviceInf
	{
		public IPEndPoint[] ep = new IPEndPoint[2];
		public int ix;    // array index
		public int addr;  // protocol address
		public int nseq;  // next seq
						  // IIN Flags
		public bool tsync_req;
		public bool db_req;   // 1 : get modtype, 2: send db
		public bool mod_probe;
		public bool soe_avail;
		public bool overflow;
		public bool unsol;
		public int unsol_set_delay;
		// 2023-6
		public bool restart_dbreq; // Application  재시작 시 db를 내린다.
		public bool restart_dbreq_tap;	// Application 재시작시 Tap db를 내린다. 
		public bool restart_tsync_req; // Application  재시작 시 시간동기를 내린다.
		public int restart_retry;
		public long last_tsync;
		public REDIS_CONTROL_REQ lastCtlReq;    // 최근에 받은 제어요청
												//
		public bool dump_req; // di dump 
		public bool ctrl_req; // di dump 
		public bool restart_test_dbreq;		// latch db
		public bool restart_test_dbreq2;    // latch/pulse 혼합 db
		public bool restart_test_dbreq3;    // pulse db

		public bool multido1_req;
		public bool multido2_req;
		public bool multido3_req;
		public bool multido4_req;
		public bool multido5_req;
		public bool multidoCancel_req;
		public bool doOff_req;
		public bool doOn_req;

		public int testDoPntNo;
		public int testDoPntVal;
		public int testDoType;		// 0 - latch type, 1 - latch/pulse 혼합 타입

		// last send frame
		public int seq;   // last seq
		public int opcode;
		public int nack_code;
		public byte[] cmdbuf = new byte[6];
		public long sendTs;  // last send Time
							 //
		public bool commfail;   // interface 1,2 모두 fail
		public DateTime dumpTime, backupServerDumpTime;
		public int[] errcount = new int[2];
		public int[] retrycount = new int[2];
		public int linecheckInterval;
		public bool[] ifstat = { true, true };
		// network interface 선택용
		public int ifsel;
		public bool installed;  // probe 성공시 1로 설정

		// module information : 모듈에서 읽은 정보
		public int real_type, real_subtype, real_id, vmaj, vmin;
		//
		public DeviceSetting set = new DeviceSetting();
		public DeviceData data = new DeviceData();
		//
		public int mtype, morder;
		// 
		public int iin;
		//
		public long[] receptionTs = new long[2];    // 데이터 수신시 마다 갱신
													// Interlock DO backup area : power on reset 후 이전 상태 복구
		public long receptionBackupTs;
		public byte[] dostatus = new byte[(int)MAX_DEF.DO_PNT_MAX];


		//public DeviceInf(int addr)
		//{
		//	this.addr = addr;

		//	string pri = String.Format("192.168.{0}.{1}", 100, 100 + addr);
		//	string sec = String.Format("192.168.{0}.{1}", 101, 100 + addr);
		//	this.ep[0] = new IPEndPoint(IPAddress.Parse(pri), 9500);
		//	this.ep[1] = new IPEndPoint(IPAddress.Parse(sec), 9500);
		//	this.restart_tsync_req = true;
		//	this.restart_dbreq = true;
		//}

		public DeviceInf(int ix, int addr, string eth0, string eth1, int port, int mtype, int morder)
		{
			this.ix = ix;
			this.addr = addr;
			this.ep[0] = new IPEndPoint(IPAddress.Parse(eth0), port);
			this.ep[1] = new IPEndPoint(IPAddress.Parse(eth1), port);
			// IOengine  재시작시에 시간동기, DB 내린다
			this.restart_tsync_req = true;
			this.restart_dbreq = true;
			this.restart_dbreq_tap = false;
			this.restart_retry = 0;
			//
			this.mtype = mtype;
			this.morder = morder;

			this.dumpTime = DateTime.Now;
			this.commfail = false;
			this.installed = true;
			this.receptionBackupTs = this.receptionTs[0] = this.receptionTs[0] = 0;


			if (this.mtype == (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI || this.mtype == (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO)
			{
				this.dump_req = true;
			}
		}

		public int GetSeq()
		{
			seq = nseq;
			nseq = (nseq + 1) % 16;
			return seq;
		}

		public int getIfNum()
		{
#if OLD_CODE
      if (ifstat[ifsel])
			{
        return ifsel;
      }
      else
			{
        int ifnext = (ifsel + 1) % 2;
        if (ifstat[ifnext])
				{
          ifsel = ifnext;
          return ifsel;
				}
        else
				{
          // if 둘다 error 상태이면 5회 마다 변경한다 
          if (++retrycount[ifsel] > 5)
					{
            retrycount[ifsel] = 0;
            ifsel = (ifsel + 1) % 2;
					}
          return ifsel;
				}
			}
#else
			// receptionTs의 초기값이 0 대신 startupTsMs를 사용
			long ts = DateTimeOffset.Now.ToUnixTimeMilliseconds();
			ifstat[0] = ((0 == receptionTs[0]) || (ts - receptionTs[0] > 5000)) ? false : true;
			ifstat[1] = ((0 == receptionTs[1]) || (ts - receptionTs[1] > 5000)) ? false : true;

			if (ifstat[ifsel])
			{
				return ifsel;
			}
			else
			{
				int ifnext = (ifsel + 1) % 2;
				if (ifstat[ifnext])
				{
					ifsel = ifnext;
					return ifsel;
				}
				else
				{
					if (++retrycount[ifsel] > 5)
					{
						retrycount[ifsel] = 0;
						ifsel = (ifsel + 1) % 2;
					}
					return ifsel;
				}
			}
#endif
		}

		public void SetModInF(byte[] data, int os)
		{
			//if ((data.Length - os) == 5)
			if ((data.Length - os) == 12)
			{
				real_type = data[os++];
				real_subtype = data[os++];
				real_id = data[os++];
				vmaj = data[os++];
				vmin = data[os++];
			}
		}

		public void DecodeIIN(int iin)
		{
			if (iin != 0)
			{
				//Console.WriteLine("IIN = {0}", iin);
			}

			if (((iin & (int)IIN.TIMEREQ) != 0))
			{
				tsync_req = true;
				mod_probe = true;
			}

			if ((iin & (int)IIN.DBREQ) != 0)
			{
				db_req = true;
			}
		}

		public int getControl()
		{
			int c = seq;
			seq = (seq + 1) % 16;
			return seq;
		}


		public void dumpStatus(SharedMemory shm)
		{
			for (int i = 0; i < set.n_point; i++)
			{
				// modIndex : 0 ~
				// point Index : 0 ~
				shm.pushEvent(real_type, set.memIndex, i, data.st[i], data.qual[i], data.ts[i]);
			}
		}


		public void dumpData(SharedMemory shm)
		{
			float[] vsum = { 0, 0, 0, 0 };
			float[] isum = { 0, 0, 0, 0 };

			for (int i = 0; i < set.n_point; i++)
			{
				// modIndex : 0 ~
				// point Index : 0 ~
				switch (real_type) //Calcualte Engineering value
				{
					case (int)RMOD_TYPE.CT:
						if (data.ai[i] < set.ai_set.minCurrent[i])
							data.ai[i] = 0;
						data.ai[i] = data.ai[i] * set.ai_set.scale[i] + set.ai_set.offset[i];
						//shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
						break;

					case (int)RMOD_TYPE.PT:
						if ((i % 4) != 0)
						{
							if (data.ai[i] < set.ai_set.minVoltage[i])
								data.ai[i] = 0;
							vsum[i / 4] += data.ai[i];
						}
						data.ai[i] = data.ai[i] * set.ai_set.scale[i] + set.ai_set.offset[i];
						//shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
						break;

					case (int)RMOD_TYPE.CPT:
						int range = i % 11;
						if (range >= 1 && range <= 3)
						{
							if (data.ai[i] < set.ai_set.minVoltage[i])
								data.ai[i] = 0;
							vsum[i / 11] += data.ai[i];
						}
						else if (range >= 4 && range <= 6)
						{
							if (data.ai[i] < set.ai_set.minCurrent[i])
								data.ai[i] = 0;
							isum[i / 11] += data.ai[i];
						}
						data.ai[i] = data.ai[i] * set.ai_set.scale[i] + set.ai_set.offset[i];
						//shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
						break;
					case (int)RMOD_TYPE.AI:
						if (set.ai_set.tap[i] == 1)
						{
							for (int j = 0; j < set.ai_set.tapLevel.Length; j++)
							{
								float midValue;
								if (data.ai[i] <= set.ai_set.tapLevel[i][j])
								{
									data.ai[i] = j + 1;
								}
								else
								{
									if (j < set.ai_set.tapLevel.Length - 1 && data.ai[i] <= set.ai_set.tapLevel[i][j + 1])
									{
										midValue = (set.ai_set.tapLevel[i][j] + set.ai_set.tapLevel[i][j + 1]) / 2;
										if (data.ai[i] <= midValue)
										{
											data.ai[i] = j + 1;
										}
										else
										{
											data.ai[i] = j + 2;
										}
									}
									else
									{
										data.ai[i] = j + 1;
									}
								}
							}
							//shm.pushEvent(real_type, set.memIndex, i, (int)data.ai[i], data.qual[i], data.ts[i]);
						}
						else
						{
							if (set.ai_set.scale[i] > 0)
								data.ai[i] = data.ai[i] * set.ai_set.scale[i] + set.ai_set.offset[i];
							//shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
						}
						break;
					default:
						break;
				}
			}
			switch (real_type)
			{
				case (int)RMOD_TYPE.PT:
					// 전압값이 0이면 주파수도 0으로 처리
					for (int i = 0; i < 4; i++)
					{
						if (vsum[i] == 0)
							data.ai[i * 4] = 0;
					}
					for (int i = 0; i < set.n_point; i++)
					{
						shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
					}
					break;
				case (int)RMOD_TYPE.CPT:
					// 전압값, 전류값이 0이면 주파수, 전력, 역률을 0으로 한다
					for (int i = 0; i < 2; i++)
					{
						if (vsum[i] == 0)
						{
							data.ai[i * 11] = 0;
						}
						if (vsum[i] == 0 || isum[i] == 0)
						{
							data.ai[i * 11 + 7] = 0;    // W
							data.ai[i * 11 + 8] = 0;    // Var
							data.ai[i * 11 + 9] = 0;    // VA
							data.ai[i * 11 + 10] = 0;   // PF
						}
					}
					// 전압값, 전류값이 0이면 주파수, 전력, 역률을 0으로 한다
					for (int i = 0; i < set.n_point; i++)
					{
						shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
					}
					break;
				case (int)RMOD_TYPE.AI:
					for (int i = 0; i < set.n_point; i++)
					{
						if (set.ai_set.tap[i] == 1)
							shm.pushEvent(real_type, set.memIndex, i, (int)data.ai[i], data.qual[i], data.ts[i]);
						else
							shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
					}
					break;
				default:
					for (int i = 0; i < set.n_point; i++)
					{
						shm.pushEvent(real_type, set.memIndex, i, data.ai[i], data.qual[i], data.ts[i]);
					}
					break;
			}
		}
	}


	public class DI_Config
	{
		public UInt16[] debounce;
		public UInt16[] pt_type;  // 모듈 정보 내릴때 사용한다 single(1), double(2)    
		public UInt16[,] phy_point = new UInt16[40, 2]; // 1 ~ 40

		public DI_Config()
		{
			this.debounce = new UInt16[40];
			for (int i = 0; i < debounce.Length; i++) {
				this.debounce[i] = 16;	// 16ms
			}
		}
	}

	public class DO_Config
	{
		public UInt16 mtype;  // DCP:1, SCP:2, Hybri:3, DCP_20:4, SCP_20:5, HYB_20:6
		public UInt16[] pt_type;  // 모듈 정보 내릴때 사용한다 single(1), double(2)    
		public UInt16[,] phy_point = new UInt16[40, 2]; // 1 ~ 40
		public UInt16[] htime;  // 제어명령에 실린다    

		public DO_Config()
		{
			this.htime = new UInt16[40];
			this.pt_type = new UInt16[40];
			this.phy_point = new UInt16[40, 2];

			for (int i = 0; i < htime.Length; i++)
			{
				if (i % 2 == 0)
					//this.htime[i] = (ushort)(1000+(i*500));  // 16ms
					this.htime[i] = (ushort)(3000);  // 16ms
				else
					this.htime[i] = 0;
				//this.phy_point[i,0] = (UInt16)(i + 1);
				//this.phy_point[i,1] = 0;
			}
		}
	}

	public class AI_Config
	{
		public UInt16 mtype;   // AI:1, PT:2, CT:3, PTCT:4
		public UInt16[] signalkind;
		public float[] scale;
		public float[] offset;
		public float[][] tapLevel;
		public int[] tap;
		public int[] minVoltage;
		public int[] minCurrent;

		public AI_Config()
		{
			this.scale = new float[8];
			this.offset = new float[8];
			this.signalkind = new UInt16[8];
			this.tapLevel = new float[8][];

			for (int i = 0; i < this.signalkind.Length; i++) {
				this.scale[i] = 1;
				this.offset[i] = 0;
				if (i>=6)
                {
					//this.signalkind[i] = (byte)(i+1); // 0 ~ 5V
					this.signalkind[i] = (byte)6; // 0 ~ 5V
				}
				else
					//this.signalkind[i] = (byte)(i + 1); // 0 ~ 5V
					this.signalkind[i] = (byte)6; // 0 ~ 5V
				/*
				this.tapLevel[i] = new float[32];
				for (int j=0; j<this.tapLevel[i].Length; j++)
        {
					if (j<2)
						this.tapLevel[i][j] = 0;
					else if (j>25)
						this.tapLevel[i][j] = 0;
					else
						this.tapLevel[i][j] = (float)((j*100)+0.1);
        }
				*/
			}
		}
	}

	public class CPT_Config
	{
		public UInt16 mtype;   // AI:1, PT:2, CT:3, PTCT:4
		public UInt16[] signalkind;
		public float[] scale;
		public float[] offset;
		public float[] ratio;
		public float[] starting;
		public float[] ctstarting;
		public float[] ptstarting;
		public float[][] tapLevel;
		public int[] tap;
		public int[] minVoltage;
		public int[] minCurrent;
		public int[] flow;

		public CPT_Config()
		{
			this.ratio = new float[4];
			this.starting = new float[4];
			this.scale = new float[22];
			this.offset = new float[22];
			this.ctstarting = new float[4];
			this.ptstarting = new float[4];
			this.flow = new int[4];

			this.ratio[0] = (float)1.0;     // ct ratio
			this.ratio[1] = (float)1.0;     // pt ratio
			this.ratio[2] = (float)1.0;     
			this.ratio[3] = (float)1.0;     
			this.starting[0] = (float)0.1;	// ct starting
			this.starting[1] = (float)10.0;	// pt starting
			this.starting[2] = (float)0.1;	
			this.starting[3] = (float)10.0;
			this.ctstarting[0] = (float)0.1;
			this.ctstarting[1] = (float)0.1;
			this.ctstarting[2] = (float)0.1;
			this.ctstarting[3] = (float)0.1;
			this.ptstarting[0] = (float)10.0;
			this.ptstarting[1] = (float)10.0;
			this.ptstarting[2] = (float)10.0;
			this.ptstarting[3] = (float)10.0;
			this.flow[0] = 0;
			this.flow[1] = 0;
			this.flow[2] = 0;
			this.flow[3] = 0;

			//for (int i = 0; i < this.ratio.Length; i++)
			//{
			//	this.ratio[i] = 1;
			//	this.starting[i] = 1;
			//}
			for (int i = 0; i < this.scale.Length; i++)
			{
				this.scale[i] = 1;
				this.offset[i] = 0;
			}
		}
	}



	public class DeviceSetting
	{
		public string name;
		public int addr;  // protocol address
		public int n_point;
		public IO_MOD_TYPE_ENUM type;
		public LMOD_SUBTYPE subtype;
		//
		public string eth0;
		public string eth1;
		// 
		public DI_Config di_set;
		public AI_Config ai_set;
		public DO_Config do_set;
		public CPT_Config cpt_set;
		//
		public int memIndex;

		public DeviceSetting()
		{

		}
		public DeviceSetting(int addr)
		{
			this.eth0 = String.Format("{0}.{1}", "192.168.100", 100 + addr);
			this.eth1 = String.Format("{0}.{1}", "192.168.101", 100 + addr);

			this.di_set = new DI_Config();
			this.do_set = new DO_Config();
			this.ai_set = new AI_Config();
			this.cpt_set = new CPT_Config();

			this.addr = addr;
		}


		// type: DI, DO, AI
		// subtype : AI, CT, PT, CPT
		public DeviceSetting(string name, int addr, IO_MOD_TYPE_ENUM type, LMOD_SUBTYPE subtype, DI_Config diset, DO_Config doset, AI_Config aiset, int memIndex, int n_point)
		{
			string eth0_net_addr = "192.168.100";
			string eth1_net_addr = "192.168.101";

			this.name = name;
			this.addr = addr;
			this.n_point = n_point;
			this.type = type;
			this.subtype = subtype;
#if flae
			//switch (type)
			//{
			//	case LMOD_TYPE.DIM:
			//		this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI;
			//		break;

			//	case LMOD_TYPE.DOM:
			//		this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO;
			//		break;

			//	case LMOD_TYPE.AIM:
			//		switch (subtype)
			//		{
			//			case LMOD_SUBTYPE.AI:
			//				this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI;
			//				break;
			//			case LMOD_SUBTYPE.CT:
			//				this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT;
			//				break;
			//			case LMOD_SUBTYPE.PT:
			//				this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT;
			//				break;
			//			case LMOD_SUBTYPE.CPT:
			//				this.iom_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT;
			//				break;
			//		}
			//		break;
			//}

			//switch (doset)
			//{
			//  case "P40":
			//    this.subtype = (int)(DO_SUB_TYPE.DO_40);
			//    break;
			//  case "P20":
			//    this.subtype = (int)(DO_TYPE.DO_20);
			//    break;
			//  default:
			//    this.subtype = 0;
			//    break;
			//}
#endif
			this.di_set = diset;
			this.do_set = doset;
			this.ai_set = aiset;
#if flase
			//   switch (doset)
			//{
			//     case "P40":
			//       this.do_set = (int)(DO_TYPE.PULSE | DO_TYPE.DO_40);
			//       break;
			//     case "P20":
			//       this.do_set = (int)(DO_TYPE.PULSE | DO_TYPE.DO_20);
			//       break;
			//     case "L40":
			//       this.do_set = (int)(DO_TYPE.LATCH | DO_TYPE.DO_40);
			//       break;
			//     case "L20":
			//       this.do_set = (int)(DO_TYPE.LATCH | DO_TYPE.DO_20);
			//       break;
			//     default:
			//       this.do_set = 0;
			//       break;
			//   }
#endif
			this.eth0 = String.Format("{0}.{1}", eth0_net_addr, 100 + addr);
			this.eth1 = String.Format("{0}.{1}", eth1_net_addr, 100 + addr);
#if flase
			// group type (di, do, ai)

			//if (type == LMOD_TYPE.AIM)
			//{
			//	this.memIndex = memIndex;
			//}
			//else if (type == LMOD_TYPE.DOM)
			//{
			//	this.memIndex = this.modIndex = memIndex;
			//}
			//else
			//{
			//	string[] token = name.Split('-');
			//	this.memIndex = this.modIndex = int.Parse(token[1]) - 1;
			//}
#endif
			this.memIndex = memIndex;
			Console.WriteLine("DeviceSetting, name={0}, addr={1}, type={2}, subtype={3}, memIndex={4}", name, addr, type, subtype, this.memIndex);
			//Set(name, id, type, subtype, debounceTime, DO_mode, aiInputType);
		}
#if flase
		//  public void Set(string name, int id, int type, byte subtype, UInt16[] debounceTime, byte DO_mode, byte[] aiInputType)
		//  { 
		//    this.name = name;
		//    this.id = id;
		//    this.type = type;
		//    //
		//    this.debounceTime = debounceTime;
		//    this.DO_mode = DO_mode;
		//    this.aiInputType = aiInputType;
		//}
#endif
		public byte[] ToBuf(int realtype, int subtype)
		{
			int ix = 0;
			byte[] buf = null;

			if (realtype == (int)RMOD_TYPE.DI)
			{
				var cfg = IOMonitor.IniManager.Load(".\\iomonitor.ini");
#if false
				buf = new byte[202];   // 2 + 2*40 = 82
#else
				buf = new byte[82];   // 2 + 2*40 = 82		
#endif
				buf[ix++] = (byte)realtype;
				buf[ix++] = (byte)subtype;
				for (int i = 0; i < di_set.debounce.Length; i++)
				{
#if false
					buf[ix++] = (byte)di_set.pt_type[i];
					buf[ix++] = (byte)di_set.phy_point[i, 0];
					buf[ix++] = (byte)di_set.phy_point[i, 1];
#endif
					//GemsConverter.putUInt16(buf, ref ix, di_set.debounce[i]);
					GemsConverter.putUInt16(buf, ref ix, (ushort)cfg.DI.DebounceArray[i]);
				}
				return buf;
			}
			else if (realtype == (int)RMOD_TYPE.DO)
			{
				var cfg = IOMonitor.IniManager.Load(".\\iomonitor.ini");
#if TEST       // hybrid 시험용 (1~20:pulse, 21~40:latch)
				for (int i = 20; i < 40; i++)
				{
					do_set.pt_type[i] = (ushort)LMOD_DO_POINT_TYPE.LATCH;
					do_set.htime[i] = 0;
				}
#endif
				if (subtype == 0)			// DB Download
                {
					//buf = new byte[202];  // 2 + 5*40 = 202
					buf = new byte[82];  // 2 + 2*40 = 82
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)subtype;
					for (int i = 0; i < do_set.htime.Length; i++)
					{
						//buf[ix++] = (byte)do_set.pt_type[i];
						//buf[ix++] = (byte)do_set.phy_point[i, 0];
						//buf[ix++] = (byte)do_set.phy_point[i, 1];
						//GemsConverter.putUInt16(buf, ref ix, do_set.htime[i]);
						GemsConverter.putUInt16(buf, ref ix, (ushort)cfg.DO.HoldTimeArray[i]);
					}
				}

				return buf;
			}
			else if (realtype == (int)RMOD_TYPE.AI)
			{
				var cfg = IOMonitor.IniManager.Load(".\\iomonitor.ini");
				if (subtype == 0)	// if subtype == 0, AI DB download
        {
					buf = new byte[74];  // 2 + 9*8 = 74
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)subtype;
					for (int i = 0; i < ai_set.scale.Length; i++)
					{
						//buf[ix++] = (byte)ai_set.signalkind[i];
						//GemsConverter.putFloat(buf, ref ix, ai_set.scale[i]);
						//GemsConverter.putFloat(buf, ref ix, ai_set.offset[i]);
						buf[ix++] = (byte)cfg.AI.TypeArray[i];
						GemsConverter.putFloat(buf, ref ix, (float)cfg.AI.ScaleArray[i]);
						GemsConverter.putFloat(buf, ref ix, (float)cfg.AI.OffsetArray[i]);
					}
					return buf;
				}
        else // if subtype == 1, download ai_tap_db
        {
					buf = new byte[1032];  // (1+128)*8 = 1032
					for (int i = 0; i < ai_set.scale.Length; i++)
          {
						buf[ix++] = 1;	// Enable
						for (int j = 0; j < ai_set.tapLevel[i].Length; j++)
						{
							GemsConverter.putFloat(buf, ref ix, ai_set.tapLevel[i][j]);
						}
          }
					return buf;
				}
			}
			else if (realtype == (int)RMOD_TYPE.CT)
			{
				float[] cfg = new float[8];
				int dx = 0;
				buf = new byte[34]; // 2 + 4*8 = 34
				buf[ix++] = (byte)realtype;
				buf[ix++] = (byte)subtype;

				cfg[dx++] = cpt_set.ratio[0];
				cfg[dx++] = cpt_set.ctstarting[0];
				cfg[dx++] = cpt_set.ratio[1];
				cfg[dx++] = cpt_set.ctstarting[1];
				cfg[dx++] = cpt_set.ratio[2];
				cfg[dx++] = cpt_set.ctstarting[2];
				cfg[dx++] = cpt_set.ratio[3];
				cfg[dx++] = cpt_set.ctstarting[3];

				for (int i = 0; i < cfg.Length; i++)
				{
					GemsConverter.putFloat(buf, ref ix, cfg[i]);
				}
				return buf;
			}
			else if (realtype == (int)RMOD_TYPE.PT)
			{
				float[] cfg = new float[8];
				int dx = 0;
				buf = new byte[34]; // 2 + 4*8 = 34
				buf[ix++] = (byte)realtype;
				buf[ix++] = (byte)subtype; ;

				cfg[dx++] = cpt_set.ratio[0];
				cfg[dx++] = cpt_set.ptstarting[0];
				cfg[dx++] = cpt_set.ratio[1];
				cfg[dx++] = cpt_set.ptstarting[1];
				cfg[dx++] = cpt_set.ratio[2];
				cfg[dx++] = cpt_set.ptstarting[2];
				cfg[dx++] = cpt_set.ratio[3];
				cfg[dx++] = cpt_set.ptstarting[3];

				for (int i = 0; i < cfg.Length; i++)
				{
					GemsConverter.putFloat(buf, ref ix, cfg[i]);
				}
				return buf;
			}
			else if (realtype == (int)RMOD_TYPE.CPT)
			{
				float[] cfg = new float[8];
				int dx = 0;
				//buf = new byte[34]; // 2 + 4*8 = 34
				buf = new byte[42]; // 2 + 4*10 = 42
				buf[ix++] = (byte)realtype;
				buf[ix++] = (byte)subtype; ;

        cfg[dx++] = cpt_set.ratio[0];
        cfg[dx++] = cpt_set.starting[0];
        cfg[dx++] = cpt_set.ratio[1];
        cfg[dx++] = cpt_set.starting[1];
				
				for (int i = 0; i < cfg.Length/2; i++)
				{
					GemsConverter.putFloat(buf, ref ix, cfg[i]);
				}
				GemsConverter.putInt32(buf, ref ix, cpt_set.flow[0]);

				dx = 0;
				cfg[dx++] = cpt_set.ratio[2];
        cfg[dx++] = cpt_set.starting[2];
        cfg[dx++] = cpt_set.ratio[3];
        cfg[dx++] = cpt_set.starting[3];
				for (int i = 0; i < cfg.Length / 2; i++)
				{
					GemsConverter.putFloat(buf, ref ix, cfg[i]);
				}
				GemsConverter.putInt32(buf, ref ix, cpt_set.flow[1]);

				//cfg[dx++] = 1;
				//cfg[dx++] = cpt_set.starting[0];
				//cfg[dx++] = 2;
				//cfg[dx++] = cpt_set.starting[1];
				//cfg[dx++] = 3;
				//cfg[dx++] = cpt_set.starting[2];
				//cfg[dx++] = 4;
				//cfg[dx++] = cpt_set.starting[3];

				//for (int i = 0; i < cfg.Length; i++)
				//{
				//	GemsConverter.putFloat(buf, ref ix, cfg[i]);
				//}
				return buf;
			}
			else
			{
				return null;
			}
		}

		public byte[] ToBuf2(int realtype, int real_subtype, int subtype)
		{
			int ix = 0;
			byte[] buf = null;

			if (realtype == (int)RMOD_TYPE.DO)
			{
				if (subtype == 0)           // DB Download
				{
					//buf = new byte[202];  // 2 + 5*40 = 202
					buf = new byte[82];  // 2 + 2*40 = 82
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)subtype;
					for (int i = 0; i < do_set.htime.Length; i++)
					{
						//buf[ix++] = (byte)do_set.pt_type[i];
						//buf[ix++] = (byte)do_set.phy_point[i, 0];
						//buf[ix++] = (byte)do_set.phy_point[i, 1];
						GemsConverter.putUInt16(buf, ref ix, do_set.htime[i]);
					}
				}
                else if (subtype == 1)      // multiple DO control
                {
                    // 40개 제어 
                    buf = new byte[241];  // 1 + 6*40 = 61
                    buf[ix++] = 40;     // 10개 제어 
                    for (int i = 0; i < 40; i++)
                    {
                        if (i % 2 == 0)
                        {
                            buf[ix++] = (byte)i;        // point number
                            buf[ix++] = (byte)CTRL_CODE.PULSE_ON;
                            GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
                        }
                        else
                        {
                            buf[ix++] = (byte)i;        // point number
                            buf[ix++] = (byte)CTRL_CODE.LATCH_ON;
                            GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
                        }
                    }
                }
                else if (subtype == 2)      // multiple DO control
				{
					// 10개 제어 
					buf = new byte[61];  // 1 + 6*10 = 61
					buf[ix++] = 10;     // 10개 제어 
					for (int i = 0; i < 10; i++)
					{
						if (i % 2 == 0)
						{
							buf[ix++] = (byte)(i + 10);        // point number
							buf[ix++] = (byte)CTRL_CODE.PULSE_ON;
							GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
						}
						else
						{
							buf[ix++] = (byte)(i + 10);        // point number
							buf[ix++] = (byte)CTRL_CODE.LATCH_ON;
							GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
						}
					}
				}
				else if (subtype == 3)      // multiple DO control
				{
					// 10개 제어 
					buf = new byte[61];  // 1 + 6*10 = 61
					buf[ix++] = 10;     // 10개 제어 
					for (int i = 0; i < 10; i++)
					{
						buf[ix++] = (byte)(i * 2 + 1);        // point number
						buf[ix++] = (byte)CTRL_CODE.LATCH_OFF;
						GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
					}
				}
				else if (subtype == 4)      // multiple DO control
				{
					// 10개 제어 
					buf = new byte[61];  // 1 + 6*10 = 61
					buf[ix++] = 10;     // 10개 제어 
					for (int i = 0; i < 10; i++)
					{
						buf[ix++] = (byte)(i * 2 + 1);        // point number
						buf[ix++] = (byte)CTRL_CODE.LATCH_ON;
						GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
					}
				}
				else if (subtype == 5)      // multiple DO Cancel
				{
					// 10개 제어 
					buf = new byte[1];  // 1 + 6*10 = 61
					buf[ix++] = 1;     // 10개 제어 
				}
				else if (subtype == 6)      // DO All off
				{
					// 20개 제어 
					buf = new byte[121];  // 1 + 6*20 = 61
					buf[ix++] = 20;     // 10개 제어 
					for (int i = 0; i < 20; i++)
					{
						buf[ix++] = (byte)(i * 2 + 1);        // point number
						buf[ix++] = (byte)CTRL_CODE.LATCH_OFF;
						GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
					}
				}
				else if (subtype == 7)      // Test DB Request
				{
					buf = new byte[82];  // 2 + 2*40 = 82
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)real_subtype;
					for (int i = 0; i < do_set.htime.Length; i++)
					{
						GemsConverter.putUInt16(buf, ref ix, 0);
					}
				}
				else if (subtype == 8)      // latch, pulse 혼합DB
				{
					buf = new byte[82];  // 2 + 2*40 = 82
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)real_subtype;
					for (int i = 0; i < do_set.htime.Length; i++)
					{
						if ((i%2) == 0)
							GemsConverter.putUInt16(buf, ref ix, 0);
						else
							GemsConverter.putUInt16(buf, ref ix, 1000);
					}
				}
				else if (subtype == 9)      // DO All off
				{
					byte count;
					if (real_subtype == 1)  // if DO40
					{
						count = 40;
						// 40개 제어 
						buf = new byte[241];	// 1 + 6*40 = 241
					}
					else
                    {
						count = 20;
						// 20개 제어 
						buf = new byte[121];    // 1 + 6*20 = 121
					}

					buf[ix++] = count;       
					for (int i = 0; i < count; i++)
					{
						buf[ix++] = (byte)i;        // point number
						buf[ix++] = (byte)CTRL_CODE.LATCH_OFF;
						GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
					}
				}
				else if (subtype == 10)      // DO All ON
				{
					byte count;
					if (real_subtype == 1)  // if DO40
					{
						count = 40;
						// 40개 제어 
						buf = new byte[241];    // 1 + 6*40 = 241
					}
					else
					{
						count = 20;
						// 20개 제어 
						buf = new byte[121];    // 1 + 6*20 = 121
					}

					buf[ix++] = count;
					for (int i = 0; i < count; i++)
					{
						buf[ix++] = (byte)i;        // point number
						buf[ix++] = (byte)CTRL_CODE.LATCH_ON;
						GemsConverter.putUInt32(buf, ref ix, do_set.htime[i]);
					}
				}
				else if (subtype == 11)      // pulse DB
				{
					buf = new byte[82];  // 2 + 2*40 = 82
					buf[ix++] = (byte)realtype;
					buf[ix++] = (byte)real_subtype;
					for (int i = 0; i < do_set.htime.Length; i++)
					{
						GemsConverter.putUInt16(buf, ref ix, 1000);
						/*
						if ((i % 3) == 0)
							GemsConverter.putUInt16(buf, ref ix, 100);
						else if ((i % 3) == 1)
							GemsConverter.putUInt16(buf, ref ix, 1000);
						else 
							GemsConverter.putUInt16(buf, ref ix, 6000);
						*/
					}
				}

				return buf;
			}
			else
			{
				return null;
			}
		}

		public byte[] ToBuf3(int realtype, int real_subtype, int subtype, int pntNo, int val)
		{
			int ix = 0;
			byte[] buf = null;

			if (realtype == (int)RMOD_TYPE.DO)
			{
				if (subtype == 0)           // test do ctrl
				{
					buf = new byte[6]; 
					buf[ix++] = (byte)pntNo;
					buf[ix++] = (byte)val;
					GemsConverter.putUInt32(buf, ref ix, 0);
				}
				
				return buf;
			}
			else
			{
				return null;
			}
		}
	}

	public class Device
	{
		public int mtype;
		public LMOD_SUBTYPE subtype;    // DO: DCP, SCP, HYB,  AI: AI, CT, PT, CPT
		public int morder;

		public byte[] distate = new byte[40];
		public float[] aiData = new float[8];
		public float[] ctData = new float[12];
		public float[] ptData = new float[16];
		public float[] ctptData = new float[22];

		public DeviceSetting dset;

		public Device(int mtype, LMOD_SUBTYPE subtype, int morder, DeviceSetting dset)
		{
			this.mtype = mtype;
			this.subtype = subtype;
			this.morder = morder;
			this.dset = dset;
		}


		public void setDi(byte[] _data)
		{
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 8; j++)
				{
					this.distate[i * 8 + j] = (byte)(_data[4 + i] & (1 << j));
				}
			}
		}
		public void setAi(byte[] _data)
		{
			int ix = 4;
			for (int i = 0; i < aiData.Length; i++)
			{
				this.aiData[i] = GemsConverter.getInt16(_data, ref ix);
			}
		}
		public void setCt(byte[] _data)
		{
			int ix = 4;
			for (int i = 0; i < ctData.Length; i++)
			{
				this.ctData[i] = GemsConverter.getFloat(_data, ref ix);
			}
		}
		public void setPt(byte[] _data)
		{
			int ix = 4;
			for (int i = 0; i < ptData.Length; i++)
			{
				this.ptData[i] = GemsConverter.getFloat(_data, ref ix);
			}
		}
		public void setCtpt(byte[] _data)
		{
			int ix = 4;
			for (int i = 0; i < ctptData.Length; i++)
			{
				this.ctptData[i] = GemsConverter.getFloat(_data, ref ix);
			}
		}



	}

	public class DeviceList
	{
		public List<Device> list = new List<Device>();
		public UInt16 port;

		public void Add(Device dev)
		{
			list.Add(dev);
		}
	}
	#endregion

}
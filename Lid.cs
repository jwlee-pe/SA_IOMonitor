// 2022-6-28
// 2022-6-29, 사용자 액션에 제어 추가
// 2022-8-8, LCCH, ITCI 추가
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
//using System.Windows.Forms;
using System.Xml;
using Lid.SharedMemory;

namespace Lid
{
	namespace SharedMemory
	{
		public enum RQ_CODE_ENUM
		{
			RQ_CODE_IO_CONTROL = 1, // request LID IO CONTROL (direct control, scl_lid --> io_comm)
			RQ_CODE_IO_UPDATE,    // update IO DATA (io_comm --> scl_lid)
			RQ_CODE_IO_INTERLOCK,
			RQ_CODE_IO_LOC_CONTROL,
		}

		// physical module type
		public enum IO_MOD_TYPE_ENUM
		{
			IO_MOD_TYPE_NONE = 0,
			IO_MOD_TYPE_DI,
			IO_MOD_TYPE_DO,
			IO_MOD_TYPE_AI,
			IO_MOD_TYPE_CT,
			IO_MOD_TYPE_PT,
			IO_MOD_TYPE_CPT,
			IO_MOD_TYPE_VIO,
			IO_MOD_TYPE_LCCH,
			IO_MOD_TYPE_ITCI, //9
			IO_MOD_TYPE_RST,
			IO_MOD_TYPE_DUAL,
			IO_MOD_TYPE_TRNS,
			IO_MOD_TYPE_GOST,
		}

		public enum MAX_DEF
		{
			DI_MOD_MAX = 20,    // module max of LID
			DI_PNT_MAX = 40,    // point max of module
			DO_MOD_MAX = 20,    // module max of LID
			DO_PNT_MAX = 40,    // point max of module
			AI_MOD_MAX = 20,    // module max of LID
			AI_PNT_MAX = 8,     // module max of module			
			CT_PNT_MAX = 12,
			PT_PNT_MAX = 16,
			CPT_PNT_MAX = 22,	// 2022-12, cskang
			//
			VIO_MOD_MAX = 20,
			VIO_PNT_MAX = 40,
			LCCH_MOD_MAX = 2,
			LCCH_PNT_MAX = 2,
			ITCI_MOD_MAX = 2,
			ITCI_PNT_MAX = 1,
			RST_MOD_MAX = 1,
			RST_PNT_MAX = 1,
			DUAL_MOD_MAX = 2,
			DUAL_PNT_MAX = 3,
			TRNS_MOD_MAX = 1,
			TRNS_PNT_MAX = 1,
			GOST_MOD_MAX = 2,
			GOST_PNT_MAX = 1,
			//
			IO_UPDATE_DATA_MAX = 40,
			CLIENT_INFO_MAX = 8,
			RX_DATA_MAX = 1000,
			RQ_QUE_DATA_MAX = 100,
		}

		public enum TSYNC_STS_ENUM
		{
			TSYNC_STS_STOP,
			TSYNC_STS_RUN,
			TSYNC_STS_FAIL,
		}


		public enum IO_QUALITY
		{
			IO_Q_GOOD = 0,  // 
			IO_Q_NO_DATA,   // not initialized, not communication
			IO_Q_OFFLINE,
		}

		public enum EVENT_TYPE
		{
			EVENT_TYPE_PROG = 0,
			// 61850 서버 상태 감시
			EVENT_TYPE_GOOSE_TX = 10,
			EVENT_TYPE_GOOSE_RX = 11,
			EVENT_TYPE_REMOTE_CTL = 12,
			EVENT_TYPE_SVR_CTL = 13,
			EVENT_TYPE_SVR_MODE = 14,
			EVENT_TYPE_TSYNC = 15,
			EVENT_TYPE_SVR_STAT = 16,
			// 입출력모듈 상태 감시
			EVENT_TYPE_MOD_STAT = 20,
			EVENT_TYPE_POINT_STAT = 21,
			EVENT_TYPE_CTL = 22,
			// 통신상태 감시
			EVENT_TYPE_OPC_LINK = 30,
			EVENT_TYPE_GTA_LINK = 31,
			EVENT_TYPE_GTB_LINK = 32,
			EVENT_TYPE_LID_STAT = 33,
			EVENT_TYPE_UNKNOWN_LINK = 34,
			// 사용자 액션
			EVENT_TYPE_CFG_CHG = 40,
			EVENT_TYPE_GTA_LOGIN = 41,
			EVENT_TYPE_SVR_ACT = 42,
			EVENT_TYPE_LOC_CTL = 43,
		}

		public enum EVENT_SUBTYPE
		{
			// 프로그램 실행 상태
			EVENT_SUBTYPE_IOE = 0,
			EVENT_SUBTYPE_HMI = 1,
			EVENT_SUBTYPE_IEC61850 = 2,
			EVENT_SUBTYPE_INTLOCK = 3,
			EVENT_SUBTYPE_MON = 4, //
			EVENT_SUBTYPE_CCLINK = 5, //DualManager
			EVENT_SUBTYPE_EvnetLogger = 6, //EventMonitor

			EVENT_SUBTYPE_GO_PUB = 100,
			EVENT_SUBTYPE_GO_SUB = 110,
			// 61850 서버 상태 감시
			EVENT_SUBTYPE_DOPR = 120,
			EVENT_SUBTYPE_SBO_SEL = 121,
			EVENT_SUBTYPE_SBO_OPR = 122,
			EVENT_SUBTYPE_SBO_CLR = 123,
			EVENT_SUBTYPE_SVR_CTL = 130,
			EVENT_SUBTYPE_SVR_RUN = 140,
			EVENT_SUBTYPE_TSYNC = 150,
			EVENT_SUBTYPE_SVR_STAT = 160,
			// 입출력모듈 상태 감시
			EVENT_SUBTYPE_MOD_STAT = 200,
			EVENT_SUBTYPE_POINT_STAT = 210,
			EVENT_SUBTYPE_CTL_DOPR = 220,
			EVENT_SUBTYPE_CTL_SBO_SEL = 221,
			EVENT_SUBTYPE_CTL_SBO_OPR = 222,
			EVENT_SUBTYPE_CTL_SBO_CLR = 223,
			// 통신상태 감시
			EVENT_SUBTYPE_OPC_LINK = 300,
			EVENT_SUBTYPE_GWA_LINK = 310,
			EVENT_SUBTYPE_GWB_LINK = 320,
			EVENT_SUBTYPE_LID_STAT = 330,
			EVENT_SUBTYPE_UNKNOWN_LINK = 340,
			// 사용자 액션
			EVENT_SUBTYPE_MOD_CFG = 400,
			EVENT_SUBTYPE_PNT_CFG = 401,
			EVENT_SUBTYPE_SCL_CFG = 402,
			EVENT_SUBTYPE_SVR_CFG = 403,
			EVENT_SUBTYPE_RTU_CFG = 404,
			EVENT_SUBTYPE_LOGIN = 410,
			EVENT_SUBTYPE_LOGOUT = 411,
			EVENT_SUBTYPE_PASSWORD = 412,
			EVENT_SUBTYPE_START = 420,
			EVENT_SUBTYPE_RESTART = 421,
			EVENT_SUBTYPE_STOP = 422,
			EVENT_SUBTYPE_REMOTE = 423,
			EVENT_SUBTYPE_LOCAL = 424,
			EVENT_SUBTYPE_ACTIVE = 425,
			EVENT_SUBTYPE_STBY = 426,
			EVENT_SUBTYPE_LOCAL_DOPER = 430,
			EVENT_SUBTYPE_LOCAL_SBO_SEL = 431,
			EVENT_SUBTYPE_LOCAL_SBO_OPR = 432,
			EVENT_SUBTYPE_LOCAL_SBO_CLR = 433,
		}

		public enum EVENT_KIND
		{
			EVENT_KIND_PROG = 0,
			EVENT_KIND_IEC61850 = 1,
			EVENT_KIND_IOM = 2,
			EVENT_KIND_COMM = 3,
			EVENT_KIND_USER = 4,
		}

		public enum CONTROL_COMMAND
		{
			TRIP = 0x80,
			CLOSE = 0x40,
			LATCH_OFF = 0x80,
			LATCH_ON = 0x40
		}

		public enum CONTROL_CODE
		{
			DIRECT_OPERATE = 0,
			SELECT,
			OPERATE,
			CANCEL
		}

		public enum SERVER_STATUS
		{
			STANDBY = 0,
			ACTIVE = 1,
			//
			REMOTE = 1,
			LOCAL = 0,
			//
			A = 1,
			B = 0
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct EVENT_LOG
		{
			public int kind, type, subtype, status;
			public _FILETIME ts;
			public int goStNum, goSeqNum;
			public int modType, modNo, pointNo;
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct EVENTLOG
		{
			public int type, item, status;
			public _FILETIME ts;
			public string reference;
			public string context;
			public string position;
			public string cdc;
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public struct MY_TIME_ST
		{
			//public _FILETIME time;
			public long time; // filetime
			ushort status;
			ushort failure;
		}

		[StructLayout(LayoutKind.Sequential)]
		public unsafe struct TIME_SYNC_ST
		{
			public int eStatus;     // 상태
			public int bClockFailure;    // ClockFailure
			public int iActiveNo;      // 0(SNTP Server 1), 1(SNTP Server 2), 2(DNP RTU)
			public MY_TIME_ST tUpdateTime;   // 마지막 갱신 시각
			public fixed byte szErrorMsg[256]; // 실패 메세지
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct COMMON_ST
		{
			public uint magic_no;
			public TIME_SYNC_ST tsync;
			public int go_count;  // goose count
		}

		[StructLayout(LayoutKind.Sequential)]
		public unsafe struct CLIENT_INFO_ST
		{
			public fixed byte ip[32];
			public int bConnect;
			public MY_TIME_ST tConnectTime;
			public MY_TIME_ST tDisconnectTime;
		}

		[StructLayout(LayoutKind.Sequential)]
		public unsafe struct GO_RX_DATA_ST
		{
			public fixed byte objref[132];
			public MY_TIME_ST time;
			public uint quality;
			public double value;
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct GO_RX_ST_ST
		{
			public int status;
			public int lastStNum;
			public int seqNum;
			public int _r;
			public MY_TIME_ST time;
			public fixed byte objref[132];
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct GO_TX_ST_ST
		{
			public int status;
			public int stNum;
			public int seqNum;
			public int _r;
			public MY_TIME_ST time;
			public fixed byte objref[132];
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct IO_MOD_ST
		{
			public int install;
			public int comm_error;
		}

		[StructLayout(LayoutKind.Explicit, Pack = 1)]
		public unsafe struct DATA_UN
		{
			[FieldOffset(0)]
			public Int32 i;
			[FieldOffset(0)]
			public float f;   // bug 수정 (2021-11-4)
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct IO_DATA_ST
		{
			public DATA_UN num;
			public MY_TIME_ST time;
			public uint quality;
		}


		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct IO_CONTROL_ST
		{
			public DATA_UN num;
			public MY_TIME_ST time;
			public UInt32 quality;
			//
			public UInt32 m_count;
			public fixed byte mstate[40];
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct IO_INFO_ST
		{
			public Int32 mod_type;  // IO_MOD_TYPE_DI, _DO, _AI, _CTPT
			public Int16 pnt_max;
			public Int16 mod_no;    // module no of LID (1~)
			public Int16 pnt_no;    // point no of module (1~)
			public Int16 code;      // direct, select, operate, cancel
		}


		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public unsafe struct RQ_IO_CONTROL_ST
		{
			public Int32 code;
			public IO_INFO_ST info;
			//public IO_CONTROL_ST data;
			public DATA_UN num;
			public MY_TIME_ST time;
			public UInt32 quality;
			public UInt32 m_count;
			public fixed byte mstate[40];
		}
		//
		//
		//
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class COMMON_CL : ConvertPacket
		{
			public COMMON_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class CLIENT_INFO_CL : ConvertPacket
		{
			public CLIENT_INFO_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class GO_RX_DATA_CL : ConvertPacket
		{
			public GO_RX_DATA_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class GO_RX_ST_CL : ConvertPacket
		{
			public GO_RX_ST_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class GO_TX_ST_CL : ConvertPacket
		{
			public GO_TX_ST_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class IO_MOD_CL : ConvertPacket
		{
			public IO_MOD_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class IO_DATA_CL : ConvertPacket
		{
			public IO_DATA_ST st;
		}
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class RQ_IO_CONTROL_CL : ConvertPacket
		{
			public RQ_IO_CONTROL_ST st;
		}

		public class GO_RX_DATA
		{
			public string objref;
			public long time;
			public uint quality;
			public double value;
		}

		public class GO_RX_ST
		{
			public int status;
			public int lastStNum;
			public int seqNum;
			public long time;
			public string objref;
		}

		public class GO_TX_ST
		{
			public int status;
			public int stNum;
			public int seqNum;
			public long time;
			public string objref;
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class SharedMemory
		{
			public const int N_CLIENT = 8;
			public const int N_GO_RX = 1000;
			public const int N_MOD = 20;
			//public const int N_DIM = 40;
			//public const int N_DOM = 40;
			//public const int N_AIM = 20;

			public int di_count, do_count, ai_count, ct_count, pt_count, cpt_count;

			public COMMON_CL common = new COMMON_CL();
			public CLIENT_INFO_CL[] client = new CLIENT_INFO_CL[N_CLIENT];

			public int go_rx_count;
			public GO_RX_DATA_CL[] go_rx = new GO_RX_DATA_CL[N_GO_RX];
			public IO_MOD_CL[] di_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] di_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.DI_PNT_MAX];
			public IO_MOD_CL[] do_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] do_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.DO_PNT_MAX];
			//
			public IO_MOD_CL[] ai_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] ai_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.AI_PNT_MAX];
			//
			public IO_MOD_CL[] ct_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] ct_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.CT_PNT_MAX];
			public IO_MOD_CL[] pt_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] pt_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.PT_PNT_MAX];
			public IO_MOD_CL[] cpt_mod = new IO_MOD_CL[N_MOD];
			public IO_DATA_CL[,] cpt_data = new IO_DATA_CL[N_MOD, (int)MAX_DEF.CPT_PNT_MAX];
			//
			public IO_MOD_CL[] lcch_mod = new IO_MOD_CL[(int)MAX_DEF.LCCH_MOD_MAX];
			public IO_DATA_CL[,] lcch_data = new IO_DATA_CL[(int)MAX_DEF.LCCH_MOD_MAX, (int)MAX_DEF.LCCH_PNT_MAX];
			public IO_MOD_CL[] itci_mod = new IO_MOD_CL[(int)MAX_DEF.ITCI_MOD_MAX];
			public IO_DATA_CL[,] itci_data = new IO_DATA_CL[(int)MAX_DEF.ITCI_MOD_MAX, (int)MAX_DEF.ITCI_PNT_MAX];
			public IO_MOD_CL[] rst_mod = new IO_MOD_CL[(int)MAX_DEF.RST_MOD_MAX];
			public IO_DATA_CL[,] rst_data = new IO_DATA_CL[(int)MAX_DEF.RST_MOD_MAX, (int)MAX_DEF.RST_PNT_MAX];
			public IO_MOD_CL[] dual_mod = new IO_MOD_CL[(int)MAX_DEF.DUAL_MOD_MAX];
			public IO_DATA_CL[,] dual_data = new IO_DATA_CL[(int)MAX_DEF.DUAL_MOD_MAX, (int)MAX_DEF.DUAL_PNT_MAX];
			public IO_MOD_CL[] trns_mod = new IO_MOD_CL[(int)MAX_DEF.TRNS_MOD_MAX];
			public IO_DATA_CL[,] trns_data = new IO_DATA_CL[(int)MAX_DEF.TRNS_MOD_MAX, (int)MAX_DEF.TRNS_PNT_MAX];
			public IO_MOD_CL[] vio_mod = new IO_MOD_CL[(int)MAX_DEF.VIO_MOD_MAX];
			public IO_DATA_CL[,] vio_data = new IO_DATA_CL[(int)MAX_DEF.VIO_MOD_MAX, (int)MAX_DEF.VIO_PNT_MAX];
			public IO_MOD_CL[] gost_mod = new IO_MOD_CL[(int)MAX_DEF.GOST_MOD_MAX];
			public IO_DATA_CL[,] gost_data = new IO_DATA_CL[(int)MAX_DEF.GOST_MOD_MAX, (int)MAX_DEF.GOST_PNT_MAX];

			//int os_common;
			//int[] os_client = new int[N_CLIENT];
			//int[] os_go_rx = new int[N_GO_RX];
			//int[] os_di_mod = new int[N_MOD];
			//int[] os_di_data = new int[N_MOD * MAX_DEF.DI_PNT_MAX];
			//int[] os_do_mod = new int[N_MOD];
			//int[] os_do_data = new int[N_MOD * N_DOM];
			//int[] os_ai_mod = new int[N_MOD];
			//int[] os_ai_data = new int[N_MOD * N_AIM];
			//


			int os;
			private MemoryMappedFile mf;
			private Mutex m;

			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_Create();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]  // Gshm_Destroy
			public static extern int Gshm_Open();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_Destroy();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PushIoData(int mtype, int mod, int point, int val, int q, Int64 t);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PushIoFloatData(int mtype, int mod, int point, float val, int q, Int64 t);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetIoData(int mod_type, int mod_no, int pnt_no, byte[] buf, out int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_SetIoData(int mod_type, int mod_no, int pnt_no, byte[] buf, int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxData(byte[] objef, byte[] buf, out int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxST(byte[] objef, byte[] buf, out int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseTxST(byte[] objef, byte[] buf, out int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PushEventLog(byte[] buf, int bufsize, byte[] objref, int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PopEventLog(byte[] buf, int bufsize, byte[] objref, int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PushEvent(byte[] buf, int bufsize, byte[] objref, int refsize, byte[] context, int consize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PopEvent(byte[] buf, int bufsize, byte[] objref, int refsize, byte[] context, int consize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxDataCount();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxDataIx(int index, byte[] buf, out int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxSTcount();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseRxSTix(int index, byte[] buf, out int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseTxSTcount();
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetGooseTxSTix(int index, byte[] buf, out int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PopCtrl(byte[] buf, out int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_PushCtrl(byte[] buf, int refsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetIoModSt(int mtype, int modId, byte[] buf, out int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_SetIoModSt(int mtype, int modId, byte[] buf, int bufsize);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetSvrST(out int _AS, out int _ST, out int _LR, out int _SM);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_SetSvrST(int _AS, int _ST, int _LR, int _SM);
			[DllImport("CommonDll.dll", CallingConvention = CallingConvention.Cdecl)]
			public static extern int Gshm_GetVersion(byte[] buf, int bufsize);


			public int Create()
			{
				try
				{
					int res = Gshm_Create();
					return res;
				}
				catch (Exception e)
				{
					Console.WriteLine("DLL을 찾을 수 없습니다:" + e.ToString());
					return -1;
				}
			}

			public int Destroy()
			{
				try
				{
					int res = Gshm_Destroy();
					return res;
				}
				catch (Exception e)
				{
					Console.WriteLine("DLL을 찾을 수 없습니다:" + e.ToString());
					return -1;
				}
			}

			public int Open()
			{
				try
				{
					int res = Gshm_Open();
					return res;
				}
				catch (Exception e)
				{
					Console.WriteLine("DLL을 찾을 수 없습니다:" + e.ToString());
					//Environment.Exit(0);
					return -1;
				}

				//bool doesNotExist = false;
				//bool unauthorized = false;
				//bool mutexWasCreated = false;

				//try
				//{
				//	m = Mutex.OpenExisting("LID Common Shared Memory Lock");
				//}
				//catch (WaitHandleCannotBeOpenedException)
				//{
				//	Debug.WriteLine("Mutex does not exist.");
				//	doesNotExist = true;
				//	return -1;
				//}
				//catch (UnauthorizedAccessException ex)
				//{
				//	Debug.WriteLine("Unauthorized access: {0}", ex.Message);
				//	unauthorized = true;
				//	return -1;
				//}

				//try
				//{
				//	mf = MemoryMappedFile.OpenExisting("LID Data Shared Memory", MemoryMappedFileRights.ReadWriteExecute);
				//	GetCommon();
				//}
				//catch (Exception e)
				//{
				//	Debug.WriteLine("SharedMemory does not exist.");
				//	return -1;
				//}
				//return 0;
			}

			//public SharedMemory()
			//{
			//}

			public SharedMemory(int di_count, int do_count, int ai_count, int ct_count, int pt_count, int cpt_count)
			{
				this.di_count = di_count;
				this.do_count = do_count;
				this.ai_count = ai_count;
				this.ct_count = ct_count;
				this.pt_count = pt_count;
				this.cpt_count = cpt_count;

				// AI
				for (int n = 0; n < (int)MAX_DEF.DI_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.DI_PNT_MAX; i++)
					{
						di_data[n, i] = new IO_DATA_CL();
					}
					for (int i = 0; i < (int)MAX_DEF.DO_PNT_MAX; i++)
					{
						do_data[n, i] = new IO_DATA_CL();
					}
					for (int i = 0; i < (int)MAX_DEF.AI_PNT_MAX; i++)
					{
						ai_data[n, i] = new IO_DATA_CL();
					}
					for (int i = 0; i < (int)MAX_DEF.CT_PNT_MAX; i++)
					{
						ct_data[n, i] = new IO_DATA_CL();
					}
					for (int i = 0; i < (int)MAX_DEF.PT_PNT_MAX; i++)
					{
						pt_data[n, i] = new IO_DATA_CL();
					}
					for (int i = 0; i < (int)MAX_DEF.CPT_PNT_MAX; i++)
					{
						cpt_data[n, i] = new IO_DATA_CL();
					}
				}
				//
				for (int n = 0; n < (int)MAX_DEF.LCCH_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.LCCH_PNT_MAX; i++)
					{
						lcch_data[n, i] = new IO_DATA_CL();
					}
				}
				//
				for (int n = 0; n < (int)MAX_DEF.ITCI_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.ITCI_PNT_MAX; i++)
					{
						itci_data[n, i] = new IO_DATA_CL();
					}
				}
				for (int n = 0; n < (int)MAX_DEF.DUAL_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.DUAL_PNT_MAX; i++)
					{
						dual_data[n, i] = new IO_DATA_CL();
					}
				}
				for (int n = 0; n < (int)MAX_DEF.GOST_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.GOST_PNT_MAX; i++)
					{
						gost_data[n, i] = new IO_DATA_CL();
					}
				}
				//
				//
				for (int n = 0; n < (int)MAX_DEF.VIO_MOD_MAX; n++)
				{
					for (int i = 0; i < (int)MAX_DEF.VIO_PNT_MAX; i++)
					{
						vio_data[n, i] = new IO_DATA_CL();
					}
				}
				//
				for (int i = 0; i < go_rx.Length; i++)
				{
					go_rx[i] = new GO_RX_DATA_CL();
				}
			}


			public string Get_DLL_version()
			{
				byte[] buf = new byte[80];
				Gshm_GetVersion(buf, buf.Length);
				string _ver = Encoding.Default.GetString(buf);
				int ix = _ver.IndexOf('\0');
				return _ver.Remove(ix);
			}

			public void GetClient(int ix)
			{
				//int n = client[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_client[ix], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	client[ix].ByteToStruct(bytes);
				//}
				//_Release();
			}

			public void SetSvrST(int activestandby, int srvStatus, int localremote, int mode)
			{
				Gshm_SetSvrST(activestandby, srvStatus, localremote, mode);
			}

			public void GetSvrST(ref int activestandby, ref int srvStatus, ref int localremote, ref int mode)
			{
				Gshm_GetSvrST(out activestandby, out srvStatus, out localremote, out mode);
			}

			public void GetLCCH(int mod, int point)
			{
				int n = lcch_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_LCCH, mod, point, buf, out nRead);
				lcch_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			public void SetLCCH(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_LCCH, mod, point, val, q, 0);
			}

			public void SetITCI(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_ITCI, mod, point, val, q, 0);
			}
			public void SetVIO(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_VIO, mod, point, val, q, 0);
			}
			public void SetVO(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_VIO, mod+5, point, val, q, 0);
			}
			public void GetITCI(int mod, int point)
			{
				int n = itci_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_ITCI, mod, point, buf, out nRead);
				itci_data[mod - 1, point - 1].ByteToStruct(buf);
			}
			public void SetGOST(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_GOST, mod, point, val, q, 0);
			}

			public void GetGOST(int mod, int point)
			{
				int n = gost_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_GOST, mod, point, buf, out nRead);
				gost_data[mod - 1, point - 1].ByteToStruct(buf);
			}
			public void GetDual(int mod, int point)
			{
				int n = dual_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DUAL, mod, point, buf, out nRead);
				dual_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			public void SetDual(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DUAL, mod, point, val, q, 0);
			}
			public void GetRst(int mod, int point)
			{
				int n = rst_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_RST, mod, point, buf, out nRead);
				rst_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			public void SetRst(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_RST, mod, point, val, q, 0);
			}
			public void GetTrns(int mod, int point)
			{
				int n = trns_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_TRNS, mod, point, buf, out nRead);
				trns_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			public void SetTrns(int mod, int point, int val, int q)
			{
				Gshm_PushIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_RST, mod, point, val, q, 0);
			}

			public void GetCommon()
			{
				//int n = common.GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_common, n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	common.ByteToStruct(bytes);
				//}
				//_Release();
			}

			public void GetGORx(int ix)
			{
				//int n = go_rx[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_go_rx[ix], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	go_rx[ix].ByteToStruct(bytes);
				//}
				//_Release();
			}

			// mod : 0 ~ 
			public void GetDIMod(int mod, int n)
			{
				//int n = di_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_di_mod[ix], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	di_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();

				for (int i = 0; i < n; i++)
				{
					GetDiChan(mod + 1, i + 1);
				}
			}

			// mod : 0 ~ 
			public void GetDOMod(int mod, int n)
			{
				//int n = do_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_do_mod[ix], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	do_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();

				for (int i = 0; i < n; i++)
				{
					GetDoChan(mod, i);
				}
			}

			// mod : 0 ~ 
			public void GetAIMod(int mtype, int mod, int n)
			{
				//int n = ai_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_ai_mod[ix], n))
				//{
				//	var bytes = new byte[n];				
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	ai_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();
				for (int i = 0; i < n; i++)
				{
					GetAiChan(mtype, mod + 1, i + 1);
				}
			}

			// mod : 0 ~ 
			public void GetCTMod(int mtype, int mod, int n)
			{
				//int n = ai_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_ai_mod[ix], n))
				//{
				//	var bytes = new byte[n];				
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	ai_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();
				for (int i = 0; i < n; i++)
				{
					GetAiChan((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT, mod + 1, i + 1);
				}
			}

			// mod : 0 ~ 
			public void GetPTMod(int mtype, int mod, int n)
			{
				//int n = ai_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_ai_mod[ix], n))
				//{
				//	var bytes = new byte[n];				
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	ai_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();
				for (int i = 0; i < n; i++)
				{
					GetAiChan((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT, mod + 1, i + 1);
				}
			}


			// mod : 0 ~ 
			public void GetCPTMod(int mtype, int mod, int n)
			{
				//int n = ai_mod[0].GetSize();

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_ai_mod[ix], n))
				//{
				//	var bytes = new byte[n];				
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	ai_mod[ix].ByteToStruct(bytes);
				//}
				//_Release();
				for (int i = 0; i < n; i++)
				{
					GetAiChan((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT, mod + 1, i + 1);
				}
			}


			// mod : 1 ~
			// point : 1 ~
			public void GetDiChan(int mod, int point)
			{
				//int n = di_data[0].GetSize();
				//int l = ix * N_DIM + cx;

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_di_data[l], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	di_data[l].ByteToStruct(bytes);
				//}
				//_Release();

				int n = di_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI, mod, point, buf, out nRead);
				di_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			public void GetVioChan(int mod, int point)
			{
				//int n = di_data[0].GetSize();
				//int l = ix * N_DIM + cx;

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_di_data[l], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	di_data[l].ByteToStruct(bytes);
				//}
				//_Release();

				int n = vio_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_VIO, mod, point, buf, out nRead);
				vio_data[mod - 1, point - 1].ByteToStruct(buf);
			}

			// mod : 1 ~
			// point : 1 ~
			public void GetDoChan(int mod, int point)
			{
				//int n = do_data[0].GetSize();
				//int l = ix * N_DOM + cx;

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_do_data[l], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	do_data[l].ByteToStruct(bytes);
				//}
				//_Release();

				int n = do_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				Gshm_GetIoData((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO, mod + 1, point + 1, buf, out nRead);
				do_data[mod, point].ByteToStruct(buf);
			}

			// mod : 1 ~
			// point : 1 ~
			public void GetAiChan(int mtype, int mod, int point)
			{
				//int n = ai_data[0].GetSize();
				//int l = ix * N_AIM + cx;

				//_Wait();
				//using (var reader = mf.CreateViewAccessor(os_ai_data[l], n))
				//{
				//	var bytes = new byte[n];
				//	reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
				//	ai_data[l].ByteToStruct(bytes);						
				//}
				//_Release();

				int n = ai_data[0, 0].GetSize(), nRead;
				var buf = new byte[n];
				int res = 0;

				switch (mtype)
				{
					case (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI:
						res = Gshm_GetIoData(mtype, mod, point, buf, out nRead);
						ai_data[mod - 1, point - 1].ByteToStruct(buf);
						break;
					case (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT:
						res = Gshm_GetIoData(mtype, mod, point, buf, out nRead);
						ct_data[mod - 1, point - 1].ByteToStruct(buf);
						break;
					case (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT:
						res = Gshm_GetIoData(mtype, mod, point, buf, out nRead);
						pt_data[mod - 1, point - 1].ByteToStruct(buf);
						break;
					case (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT:
						res = Gshm_GetIoData(mtype, mod, point, buf, out nRead);
						cpt_data[mod - 1, point - 1].ByteToStruct(buf);
						break;
				}

			}

			public int pushEventLog(C_EVENT_LOG_REF_ST elog, string objref)
			{

				byte[] buf = elog.st.StructToByte();
				byte[] refbuf = null;

				if (objref != null)
				{
					refbuf = Encoding.UTF8.GetBytes(objref);
					return Gshm_PushEventLog(buf, buf.Length, refbuf, refbuf.Length);
				}
				else
				{
					return Gshm_PushEventLog(buf, buf.Length, null, 0);
				}
			}

			public int popEventLog(C_EVENT_LOG_REF_ST elog)
			{
				byte[] buf = elog.st.StructToByte();
				byte[] refbuf = new byte[132];
				int refsize = refbuf.Length;
				int res = Gshm_PopEventLog(buf, buf.Length, refbuf, refsize);
				if (res >= 0)
				{
					elog.st.ByteToStruct(buf);
					string t = Encoding.Default.GetString(refbuf);
					int ix = t.IndexOf('\0');
					if (ix >= 0)
					{
						elog.objref = t.Remove(ix);
					}
				}
				return res;
			}

			public int pushEvent(C_EVENTLOG_REF_ST elog, string objref, string context)
			{

				byte[] buf = elog.st.StructToByte();
				byte[] refbuf = null;
				byte[] conbuf = null;
				if (objref != null && context != null)
				{
					refbuf = Encoding.UTF8.GetBytes(objref);
					conbuf = Encoding.UTF8.GetBytes(context);
					return Gshm_PushEvent(buf, buf.Length, refbuf, refbuf.Length, conbuf, conbuf.Length);
				}
				else
				{
					return Gshm_PushEvent(buf, buf.Length, null, 0, null, 0);
				}
			}

			public int popEvent(C_EVENTLOG_REF_ST elog)
			{
				byte[] buf = elog.st.StructToByte();
				byte[] refbuf = new byte[132];
				byte[] conbuf = new byte[132];
				int consize = conbuf.Length;
				int refsize = refbuf.Length;
				int res = Gshm_PopEvent(buf, buf.Length, refbuf, refsize, conbuf, consize);
				if (res >= 0)
				{
					elog.st.ByteToStruct(buf);
					string t = Encoding.Default.GetString(refbuf);
					int ix = t.IndexOf('\0');
					if (ix >= 0)
					{
						elog.objref = t.Remove(ix);
					}
				}
				return res;
			}

			public int getGooseRxCount()
			{
				return Gshm_GetGooseRxDataCount();
			}

			public GO_RX_DATA_CL _getGooseRxDataIx(int index)
			{
				GO_RX_DATA_CL godata = new GO_RX_DATA_CL();

				byte[] buf = godata.StructToByte();
				int bufsize = buf.Length;
				int res = Gshm_GetGooseRxDataIx(index, buf, out bufsize);
				if (res == 0)
				{
					godata.ByteToStruct(buf);
					return godata;
				}
				else
				{
					return null;
				}
			}

			public GO_RX_DATA getGooseRxDataIx(int index)
			{
				GO_RX_DATA_CL _go = _getGooseRxDataIx(index);
				if (_go != null)
				{
					GO_RX_DATA go = new GO_RX_DATA();

					go.quality = _go.st.quality;
					go.value = _go.st.value;
					go.time = _go.st.time.time;
					unsafe
					{
						StringBuilder sb = new StringBuilder();
						fixed (byte* ptr = &_go.st.objref[0])
						{
							//for (int j = 0; j < 132; j++)
							//{
							//  sb.Append((char)ptr[j]);
							//}
							go.objref = new string((sbyte*)ptr);
							//Debug.WriteLine("Rx Goose Count = {0}: {1}", i, ns);
						}
					}

					return go;
				}
				else
				{
					return null;
				}
			}

			public int getGooseRxSTcount()
			{
				return Gshm_GetGooseRxSTcount();
			}

			GO_RX_ST_CL _getGooseRxSTix(int index)
			{
				GO_RX_ST_CL godata = new GO_RX_ST_CL();

				byte[] buf = godata.StructToByte();
				int bufsize = buf.Length;
				int res = Gshm_GetGooseRxSTix(index, buf, out bufsize);
				if (res == 0)
				{
					godata.ByteToStruct(buf);
					return godata;
				}
				else
				{
					return null;
				}
			}


			public GO_RX_ST getGooseRxSTix(int ix)
			{
				GO_RX_ST_CL _go = _getGooseRxSTix(ix);
				if (_go != null)
				{
					GO_RX_ST godata = new GO_RX_ST();
					godata.lastStNum = _go.st.lastStNum;
					godata.seqNum = _go.st.seqNum;
					godata.status = _go.st.status;
					godata.time = _go.st.time.time;
					unsafe
					{
						StringBuilder sb = new StringBuilder();
						fixed (byte* ptr = &_go.st.objref[0])
						{
							godata.objref = new string((sbyte*)ptr);
						}
					}
					return godata;
				}
				else
				{
					return null;
				}
			}


			public int getGooseTxSTcount()
			{
				return Gshm_GetGooseTxSTcount();
			}

			GO_TX_ST_CL _getGooseTxSTix(int index)
			{
				GO_TX_ST_CL godata = new GO_TX_ST_CL();

				byte[] buf = godata.StructToByte();
				int bufsize = buf.Length;
				int res = Gshm_GetGooseTxSTix(index, buf, out bufsize);
				if (res == 0)
				{
					godata.ByteToStruct(buf);
					return godata;
				}
				else
				{
					return null;
				}
			}

			public GO_TX_ST getGooseTxSTix(int index)
			{
				GO_TX_ST_CL _go = _getGooseTxSTix(index);
				if (_go != null)
				{
					GO_TX_ST godata = new GO_TX_ST();
					godata.status = _go.st.status;
					godata.seqNum = _go.st.seqNum;
					godata.stNum = _go.st.stNum;
					godata.time = _go.st.time.time;

					unsafe
					{
						StringBuilder sb = new StringBuilder();
						fixed (byte* ptr = &_go.st.objref[0])
						{
							godata.objref = new string((sbyte*)ptr);
						}
					}

					return godata;
				}
				else
				{
					return null;
				}
			}

			public int pushEvent(int mtype, int mod, int point, int stval, int q, long t)
			{
				return Gshm_PushIoData(mtype, mod + 1, point + 1, stval, q, t);
			}

			public int pushEvent(int mtype, int mod, int point, float stval, int q, long t)
			{
				return Gshm_PushIoFloatData(mtype, mod + 1, point + 1, stval, q, t);
			}

			public RQ_IO_CONTROL_CL getIoCtlData()
			{
				RQ_IO_CONTROL_CL c = new RQ_IO_CONTROL_CL();

				byte[] buf = c.StructToByte();
				int bufsize = buf.Length;
				int res = Gshm_PopCtrl(buf, out bufsize);
				if (res == 0)
				{
					c.ByteToStruct(buf);
					return c;
				}
				else
				{
					return null;
				}
			}

			public int putIoCtlData(RQ_IO_CONTROL_CL ctl)
			{
				byte[] buf = ctl.StructToByte();
				int res = Gshm_PushCtrl(buf, buf.Length);
				return res;
			}

			public int setIoModStatus(int mtype, int modId, IO_MOD_CL modSt)
			{
				byte[] buf = modSt.StructToByte();
				return Gshm_SetIoModSt(mtype, modId, buf, buf.Length);
			}


			public IO_MOD_CL getIoModStatus(int mtype, int modId)
			{
				IO_MOD_CL modSt = new IO_MOD_CL();
				byte[] buf = modSt.StructToByte();
				int bufsize = 0;
				int res = Gshm_GetIoModSt(mtype, modId, buf, out bufsize);
				if (res == 0)
				{
					modSt.ByteToStruct(buf);
					return modSt;
				}
				else
				{
					return null;
				}
			}



			public UInt64 DateTimeToUnixTime(DateTime dateTime)
			{
				DateTime unixStart = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
				long unixTimeStampInTicks = (dateTime.ToUniversalTime() - unixStart).Ticks;
				double sec = (double)unixTimeStampInTicks / TimeSpan.TicksPerSecond;
				double ms = sec * 1000f;
				return (UInt64)ms;
			}


			[DllImport("kernel32.dll")]
			public static extern void GetSystemTimeAsFileTime(out _FILETIME lpSystemTimeAsFileTime);

			[DllImport("kernel32.dll")]
			public static extern void FileTimeToLocalFileTime(_FILETIME lpFileTime, out _FILETIME lpSystemTimeAsFileTime);

			public _FILETIME GetFileTime()
			{
				_FILETIME t;
				GetSystemTimeAsFileTime(out t);
				return t;
			}

			public void InstallModule(int di_count, int do_count, int ai_count, int ct_count, int pt_count, int cpt_count)
			{
				IO_MOD_CL modst = new IO_MOD_CL();
				for (int i = 0; i < (int)MAX_DEF.DI_MOD_MAX; i++)
				{
					modst.st.install = (i < di_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI, i + 1, modst);
				}
				//
				for (int i = 0; i < (int)MAX_DEF.DO_MOD_MAX; i++)
				{
					modst.st.install = (i < do_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO, i + 1, modst);
				}
				//
				for (int i = 0; i < (int)MAX_DEF.AI_MOD_MAX; i++)
				{
					modst.st.install = (i < ai_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI, i + 1, modst);
				}
				//
				for (int i = 0; i < (int)MAX_DEF.AI_MOD_MAX; i++)
				{
					modst.st.install = (i < ct_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT, i + 1, modst);
				}
				//
				for (int i = 0; i < (int)MAX_DEF.AI_MOD_MAX; i++)
				{
					modst.st.install = (i < pt_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT, i + 1, modst);
				}
				//
				for (int i = 0; i < (int)MAX_DEF.AI_MOD_MAX; i++)
				{
					modst.st.install = (i < cpt_count) ? 1 : 0;
					modst.st.comm_error = 0;
					setIoModStatus((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT, i + 1, modst);
				}
			}


			public void setComError(int mtype, int modId, int status)
			{
				IO_MOD_CL modst = getIoModStatus(mtype, modId + 1);
				if (modst != null)
				{
					modst.st.comm_error = status;
					setIoModStatus(mtype, modId, modst);
				}
			}

			public _FILETIME GetFileTimeST()
			{
				_FILETIME ft;
				long utc = DateTime.Now.ToFileTimeUtc();
				ft.DateTimeLow = (UInt32)utc;
				ft.DateTimeHigh = (UInt32)(utc >> 32);
				return ft;
			}
		}

        //
        //
        //
        [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Ansi)]
		public class ConvertPacket
		{
			//// 받은 패킷 바이트를 구조체화함
			public byte[] StructToByte()
			{
				byte[] buffer = new byte[Marshal.SizeOf(this)];
				unsafe
				{
					fixed (byte* fixed_buffer = buffer)
					{
						Marshal.StructureToPtr(this, (IntPtr)fixed_buffer, false);
					}
				}
				return buffer;
			}

			public int StructToBuf(byte[] buffer, ref int os)
			{
				unsafe
				{
					fixed (byte* fixed_buffer = &buffer[os])
					{
						Marshal.StructureToPtr(this, (IntPtr)fixed_buffer, false);
					}
				}
				//os += Marshal.SizeOf(this);
				os += Marshal.SizeOf(this);
				return os;
			}
			public object ByteToStruct(byte[] by)
			{
				GCHandle handle = GCHandle.Alloc(by, GCHandleType.Pinned);
				IntPtr buffer = handle.AddrOfPinnedObject();
				Marshal.PtrToStructure(buffer, this);
				handle.Free();
				return this;
			}

			public object BufToStruct(byte[] buffer, ref int os)
			{
				int size = Marshal.SizeOf(this);
				IntPtr ptr = Marshal.AllocHGlobal(size);
				Marshal.Copy(buffer, os, ptr, size);
				Marshal.PtrToStructure(ptr, this);
				Marshal.FreeHGlobal(ptr);

				os += size;
				return this;
			}

			//public object Read(MemoryMappedFile mf, int os)
			//{
			//	using (var reader = mf.CreateViewAccessor(os, GetSize()))
			//	{
			//		var bytes = new byte[GetSize()];
			//		reader.ReadArray<byte>(0, bytes, 0, bytes.Length);
			//		return ByteToStruct(bytes);
			//	}
			//}

			//public void Write(MemoryMappedFile mf, int os)
			//{
			//	using (var writer = mf.CreateViewAccessor(os, GetSize()))
			//	{
			//		byte[] buffer = StructToByte();
			//		var bytes = buffer;
			//		writer.WriteArray<byte>(0, bytes, 0, bytes.Length);
			//	}
			//}

			public int GetSize()
			{
				return Marshal.SizeOf(this);
			}

			[DllImport("kernel32.dll")]
			static extern void GetSystemTimeAsFileTime(out _FILETIME lpSystemTimeAsFileTime);
			public _FILETIME GetFileTime()
			{
				_FILETIME ft1 = new _FILETIME();
				GetSystemTimeAsFileTime(out ft1);
				return ft1;
			}
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct _FILETIME
		{
			public uint DateTimeLow;
			public uint DateTimeHigh;
		}

		public unsafe struct _MY_TIME_ST
		{
			public _FILETIME time;
			public UInt16 status;
			public UInt16 failure;
		}
		//public unsafe struct _IO_UPDATE_INT_ST
		//{
		//	public Int16 pnt_no;  // point no of module (1~)
		//	public Int32 value;
		//	public _MY_TIME_ST time;
		//	public UInt32 quality;
		//}
		//public unsafe struct _IO_UPDATE_FLOAT_ST
		//{
		//	public Int16 pnt_no;  // point no of module (1~)
		//	public float value;  // for mmu
		//	public _MY_TIME_ST time;
		//	public UInt32 quality;
		//}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_IO_UPDATE_INT_ST : ConvertPacket
		{
			public Int32 pnt_no;  // point no of module (1~)
			public Int32 value;
			public _MY_TIME_ST ts;
			public UInt32 quality;

			public C_IO_UPDATE_INT_ST()
			{

			}

			public C_IO_UPDATE_INT_ST(Int16 pnt_no, bool value)
			{
				this.pnt_no = pnt_no;
				this.value = (value) ? 1 : 0;
				this.quality = (UInt32)IO_QUALITY.IO_Q_GOOD;

				this.ts.time = this.GetFileTime();
				this.ts.status = (ushort)TSYNC_STS_ENUM.TSYNC_STS_RUN;
				this.ts.failure = 0;
			}
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_IO_UPDATE_FLOAT_ST : ConvertPacket
		{
			public Int32 pnt_no;  // point no of module (1~)
			public float value;
			public _MY_TIME_ST ts;
			public UInt32 quality;

			public C_IO_UPDATE_FLOAT_ST()
			{

			}
			public C_IO_UPDATE_FLOAT_ST(Int16 pnt_no, float value)
			{
				this.pnt_no = pnt_no;
				this.value = value;
				this.quality = (UInt32)IO_QUALITY.IO_Q_GOOD;

				this.ts.time = this.GetFileTime();
				this.ts.status = (ushort)TSYNC_STS_ENUM.TSYNC_STS_RUN;
				this.ts.failure = 0;
			}
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_RQ_IO_UPDATE_HEAD_ST : ConvertPacket
		{
			public RQ_CODE_ENUM code;    // Request Code, key
			public IO_MOD_TYPE_ENUM mod_type;  // IO_MOD_TYPE_DI, _DO, _AI, _CTPT
			public Int16 mod_no;    // module no of LID (1~)
			public Int16 count;     // count of IO data
									//IO_UPDATE_DATA_ST data; //data[40];

			public C_RQ_IO_UPDATE_HEAD_ST(RQ_CODE_ENUM code, IO_MOD_TYPE_ENUM mod_type, int mod_no, int count)
			{
				this.code = code;
				this.mod_type = mod_type;
				this.mod_no = (Int16)mod_no;
				this.count = (Int16)count;
			}
		}


		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_EVENT_LOG_ST : ConvertPacket
		{
			public int kind, type, subtype, status;
			//public _FILETIME ts;
			public long ts;
			public int goStNum, goSeqNum;
			public int modType, modNo, modPoint;

			public C_EVENT_LOG_ST()
			{
			}
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_EVENT_LOG_REF_ST : ConvertPacket
		{
			public C_EVENT_LOG_ST st = new C_EVENT_LOG_ST();
			public string objref = null;

			public C_EVENT_LOG_REF_ST()
			{
			}
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_EVENTLOG_ST : ConvertPacket
		{
			public int type, item, status;
			//public _FILETIME ts;
			public long ts;
			public string reference;
			public string context;
			public string position;

			public C_EVENTLOG_ST()
			{
			}
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class C_EVENTLOG_REF_ST : ConvertPacket
		{
			public C_EVENTLOG_ST st = new C_EVENTLOG_ST();
			public string objref = null;

			public C_EVENTLOG_REF_ST()
			{
			}
		}
	}

	//public class RQ_IO_UPDATE
	//{
	//	C_RQ_IO_UPDATE_HEAD_ST h = new C_RQ_IO_UPDATE_HEAD_ST();
	//	C_IO_UPDATE_DATA_ST[] data = new C_IO_UPDATE_DATA_ST[(int)MAX_DEF.IO_UPDATE_DATA_MAX];

	//	public RQ_IO_UPDATE(int mod_no)
	//	{
	//		h.code = RQ_CODE_ENUM.RQ_CODE_IO_UPDATE;
	//		h.count = 0;
	//		h.mod_no = (short)mod_no;
	//		h.mod_type = IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI;

	//		for (int i = 0; i < data.Length; i++)
	//		{
	//			data[i] = new C_IO_UPDATE_DATA_ST();
	//		}
	//	}


	//	[DllImport("kernel32.dll")]
	//	public static extern void GetSystemTimeAsFileTime(out FILETIME lpSystemTimeAsFileTime);
	//	public FILETIME GetFileTime()
	//	{
	//		FILETIME myTime = new FILETIME();
	//		GetSystemTimeAsFileTime(out myTime);

	//		Console.WriteLine("ts = {0}", myTime.DateTimeLow | myTime.DateTimeHigh << 32);
	//		return myTime;
	//	}

	namespace IPC
	{
		public class _IPC
		{

			[DllImport("kernel32.dll")]
			static extern uint WaitForSingleObject(IntPtr handles, uint milliseconds);

			[DllImport("kernel32.dll")]
			static extern uint ReleaseMutex(IntPtr handles);
			[DllImport("kernel32.dll")]
			static extern IntPtr OpenMutex(uint dwDesiredAccess, bool bInheritHandle, string lpName);
			[DllImport("kernel32.dll", SetLastError = true)]
			static extern IntPtr CreateMutex(IntPtr lpMutexAttributes, bool bInitialOwner, string lpName);
			[DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
			public static extern IntPtr CreateFile(
					 [MarshalAs(UnmanagedType.LPTStr)] string filename,
					 [MarshalAs(UnmanagedType.U4)] FileAccess access,
					 [MarshalAs(UnmanagedType.U4)] FileShare share,
					 IntPtr securityAttributes, // optional SECURITY_ATTRIBUTES struct or IntPtr.Zero
					 [MarshalAs(UnmanagedType.U4)] FileMode creationDisposition,
					 [MarshalAs(UnmanagedType.U4)] FileAttributes flagsAndAttributes,
					 IntPtr templateFile);

			[DllImport("kernel32.dll")]
			static extern bool WriteFile(IntPtr hFile, byte[] lpBuffer,
				uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten,
				[In] ref System.Threading.NativeOverlapped lpOverlapped);
			[DllImport("kernel32.dll")]
			static extern uint GetLastError();
			//
			//
			//

			//
			public IntPtr iopipe;
			//
			public int Open()
			{
				iopipe = CreateFile(
					"\\\\.\\pipe\\iopipe",
					FileAccess.Read | FileAccess.Write,
					FileShare.None,
					(IntPtr)0,
					FileMode.Open,
					0,
					(IntPtr)0
					);

				if (iopipe == (IntPtr)0 || iopipe == (IntPtr)0xffffffff)
				{
					Debug.WriteLine("Error CreateFile");
					return -1;
				}
				return 0;
			}

			public void Close()
			{
			}

			public int PipeIo_Write(byte[] buf)
			{
				bool fSuccess;
				uint cbWritten;
				System.Threading.NativeOverlapped lpOverlapped = new System.Threading.NativeOverlapped();

				// Read from the pipe. 
				fSuccess = WriteFile(
					iopipe,    // pipe handle 
					buf,    // buffer to receive reply 
					(uint)buf.Length,  // size of buffer 
					out cbWritten,  // number of bytes read 
					ref lpOverlapped);    // not overlapped 

				if (!fSuccess)
				{
					Console.WriteLine("WriteFile failed, error = {0}", GetLastError());
					return -1;
				}
				else
					return 0;
			}
			public int SendIoUpdate(byte[] buf)
			{
				return PipeIo_Write(buf);
			}
		}
	}
	//
	//
	//
	namespace GemsConverter
	{
		[StructLayout(LayoutKind.Sequential)]
		public struct _FILETIME
		{
			public uint DateTimeLow;
			public uint DateTimeHigh;
		}

		public static class GemsConverter
		{
			// byte Array를 String으로 변환 
			public static string ByteToString(byte[] byteVal)
			{
				string str = Encoding.Default.GetString(byteVal);
				return str;
			}
			public static byte[] getByte(byte[] buf, ref int pos, int length)
			{
				byte[] dst = new byte[length];
				Buffer.BlockCopy(buf, pos, dst, 0, length);
				pos += length;
				return dst;
			}


			public static void putUInt32(byte[] buf, ref int pos, UInt32 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}

			public static void putUInt64(byte[] buf, ref int pos, UInt64 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}

			public static void putInt64(byte[] buf, ref int pos, Int64 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}
			public static void putInt32(byte[] buf, ref int pos, Int32 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}


			public static void putFloat(byte[] buf, ref int pos, float v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}

			public static void putUInt16(byte[] buf, ref int pos, UInt16 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}

			public static void putUInt16BE(byte[] buf, ref int pos, UInt16 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				buf[pos] = temp[1];
				buf[pos + 1] = temp[0];
				pos += temp.Length;
			}

			public static void putInt16(byte[] buf, ref int pos, Int16 v)
			{
				byte[] temp = BitConverter.GetBytes(v);
				Buffer.BlockCopy(temp, 0, buf, pos, temp.Length);
				pos += temp.Length;
			}


			public static UInt32 getUInt32(byte[] buf, ref int pos)
			{
				UInt32 rv = BitConverter.ToUInt32(buf, pos);
				pos += 4;
				return rv;
			}
			public static Int32 getInt32(byte[] buf, ref int pos)
			{
				Int32 rv = BitConverter.ToInt32(buf, pos);
				pos += 4;
				return rv;
			}
			public static float getFloat(byte[] buf, ref int pos)
			{
				float rv = BitConverter.ToSingle(buf, pos);
				pos += 4;
				return rv;
			}
			public static UInt16 getUInt16(byte[] buf, ref int pos)
			{
				UInt16 rv = BitConverter.ToUInt16(buf, pos);
				pos += 2;
				return rv;
			}

			public static UInt16 getUInt16BE(byte[] buf, ref int pos)
			{
				byte[] temp = new byte[2];
				temp[1] = buf[pos];
				temp[0] = buf[pos + 1];
				UInt16 rv = BitConverter.ToUInt16(temp, 0);
				pos += 2;
				return rv;
			}

			public static Int16 getInt16(byte[] buf, ref int pos)
			{
				Int16 rv = BitConverter.ToInt16(buf, pos);
				pos += 2;
				return rv;
			}

			public static UInt64 getUInt64(byte[] buf, ref int pos)
			{
				UInt64 rv = BitConverter.ToUInt64(buf, pos);
				pos += 8;
				return rv;
			}

			public static Int64 getInt64(byte[] buf, ref int pos)
			{
				Int64 rv = BitConverter.ToInt64(buf, pos);
				pos += 8;
				return rv;
			}

			// sec를 반환, linux, time() 함수
			public static long DateTimeToUnixTime(DateTime dateTime)
			{
				//DateTime unixStart = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
				//long unixTimeStampInTicks = (dateTime.ToUniversalTime() - unixStart).Ticks;
				//double sec = (double)unixTimeStampInTicks / TimeSpan.TicksPerSecond;
				//double ms = sec * 1000f;
				//return (UInt64)ms;				
				return DateTimeOffset.Now.ToUnixTimeSeconds();
			}

			// UTC 시간을 ms로 표현한 시간
			public static Int64 GetUtcTimeMs()
			{
				//DateTime unixStart = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
				//long unixTimeStampInTicks = (DateTime.Now.ToUniversalTime() - unixStart).Ticks;
				//double sec = (double)unixTimeStampInTicks / TimeSpan.TicksPerSecond;
				//double ms = sec * 1000f;
				//return (Int64)ms;
				return DateTimeOffset.Now.ToUnixTimeMilliseconds();
			}

			// UTC 시간을 ms로 표현한 시간
			public static UInt64 ConvertFileT()
			{
				DateTime unixStart = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
				long unixTimeStampInTicks = (DateTime.Now.ToUniversalTime() - unixStart).Ticks;
				double sec = (double)unixTimeStampInTicks / TimeSpan.TicksPerSecond;
				double ms = sec * 1000f;
				return (UInt64)ms;
			}

			// SOE 시간 변환
			public static long UtcMsToFileTime(long utc_ms)
			{
				long utc_100ns = utc_ms * 10000;
				long filetime = utc_100ns + (11644473600 * 10000000);
				return filetime;
			}

			public static long FileTimeToUtcMs(_FILETIME ft)
			{
				long diff = 116444736000000000;
				long utc = ft.DateTimeLow + (long)ft.DateTimeHigh << 32;
				return utc - diff;
			}

			public static long GetFileTime()
			{
				return DateTime.Now.ToFileTimeUtc();
			}

			//[DllImport("kernel32.dll")]
			//public static extern void GetSystemTimeAsFileTime(out _FILETIME lpSystemTimeAsFileTime);

			//public static _FILETIME GetFileTimeST()
			//{
			//	_FILETIME t;
			//	long utc = DateTime.Now.ToFileTimeUtc();
			//	t.DateTimeLow = (UInt32)utc;
			//	t.DateTimeHigh = (UInt32)(utc >> 32);
			//}
		}
	}
	//
	//
	//
	namespace Iom
	{
		// logical module type
		public enum LMOD_TYPE
		{
			NULL = 0,
			DIM,
			DOM,
			AIM,
		}

		// DO 만 사용
		public enum LMOD_SUBTYPE
		{
			NULL = 0,
			DCP = 1,
			SCP = 2,
			HYB = 3,
			DCP_20 = 4,
			SCP_20 = 5,
			HYB_20 = 6,
		}
		// Control Point Type 추가
		public enum LMOD_DO_POINT_TYPE
		{
			NULL =0,
			LATCH=1,
			PUSLE=2,
		}

		public enum LMOD_AI_SIGKIND
		{
			NULL = 0,
			_1kOhm,
			_10kOhm,
			_PT100,
			_1mA,
			_20mA,
			_5V
		}

		public enum OPCODE
		{
			ACK = 0,
			NACK = 1,
			DI_DUMP = 2,
			EVENT_DUMP = 3,
			DO_DUMP = 4,
			AI_DUMP = 5,
			CT_DUMP = 6,
			PT_DUMP = 7,
			CPT_DUMP = 8,
			SELECT = 9,
			OPERATE = 10,
			DIRECT_OPERATE = 11,
			TIMESYNCH = 12,
			DB_DOWNLOAD = 13,
			DB_UPLOAD = 14,
			GET_MODINF = 15,
			DIRECT_MULTI = 16,
			CANCEL = 17,
			DI_DUMP2 = 18,
			DB_DOWNLOAD_TAP = 19,
			UNSOL_CTL = 31,
			CALIBRATION = 32
		}

		public enum IIN
		{
			UNSOL = 0x8,
			OVERFLOW = 0x10,
			SOE = 0x20,
			DBREQ = 0x40,
			TIMEREQ = 0x80
		}

		public enum CONTROL_TYPE
		{
			SBO = 1,
			DIRECT = 2
		}

		public enum CONTROL_CMD
		{
			TRIP = 0x80,
			CLOSE = 0x40,
		}

		public enum RMOD_TYPE
		{
			NULL = 0,
			DI,
			DO,
			AI,
			CT,
			PT,
			CPT,
		}
	}

	//namespace Redis
	//{
	//	public class Redis
	//	{
	//		private ConnectionMultiplexer redisConnection;
	//		private IDatabase db;
	//		private int redisFail = 0;

	//		public bool init(string host, int timeout, int db)
	//		{
	//			try
	//			{
	//				ConfigurationOptions options = new ConfigurationOptions()
	//				{
	//					EndPoints = { { host, 6379 } },
	//					AllowAdmin = true,
	//					ConnectTimeout = timeout,
	//				};
	//				this.redisConnection = ConnectionMultiplexer.Connect(options);
	//				if (this.redisConnection.IsConnected)
	//				{
	//					this.db = this.redisConnection.GetDatabase(db);
	//					return true;
	//				}
	//				return false;

	//			}
	//			catch (Exception e)
	//			{
	//				return false;
	//			}
	//		}
	//		public bool checkRedis(string host, int timeout)
	//		{
	//			try
	//			{
	//				ConfigurationOptions options = new ConfigurationOptions()
	//				{
	//					EndPoints = { { host, 6379 } },
	//					AllowAdmin = true,
	//					ConnectTimeout = timeout,
	//				};
	//				this.redisConnection = ConnectionMultiplexer.Connect(options);
	//				if (this.redisConnection.IsConnected)
	//				{
	//					this.redisConnection.Close();
	//					return true;
	//				}
	//				else
	//				{
	//					return false;
	//				}
	//			}
	//			catch (Exception e)
	//			{
	//				return false;
	//			}
	//		}
	//		public bool init(string host, int db)
	//		{
	//			try
	//			{
	//				this.redisConnection = ConnectionMultiplexer.Connect(host + ":6379");
	//				if (this.redisConnection.IsConnected)
	//				{
	//					this.db = this.redisConnection.GetDatabase(db);
	//					return true;
	//				}
	//				else
	//				{
	//					Console.WriteLine("Error on ConnectionMultiplexer.Connect()");
	//					return false;
	//				}

	//			}
	//			catch (Exception e)
	//			{
	//				Console.WriteLine(e.ToString());
	//				return false;
	//			}
	//		}

	//		public bool init(string host)
	//		{
	//			try
	//			{
	//				this.redisConnection = ConnectionMultiplexer.Connect(host + ":6379");
	//				if (this.redisConnection.IsConnected)
	//				{
	//					this.db = this.redisConnection.GetDatabase(0);
	//					return true;
	//				}
	//				return false;

	//			}
	//			catch (Exception e)
	//			{
	//				return false;
	//			}
	//		}
	//		public bool init()
	//		{
	//			try
	//			{
	//				this.redisConnection = ConnectionMultiplexer.Connect("127.0.0.1:6379");
	//				if (this.redisConnection.IsConnected)
	//				{
	//					this.db = this.redisConnection.GetDatabase(0);
	//					return true;
	//				}
	//				return false;

	//			}
	//			catch (Exception e)
	//			{
	//				return false;
	//			}
	//		}

	//		public bool changedb(int db)
	//		{

	//			if (this.redisConnection.IsConnected)
	//			{
	//				this.db = this.redisConnection.GetDatabase(db);
	//				return true;
	//			}
	//			return false;
	//		}

	//		public bool searchKey(string key)
	//		{
	//			return this.db.KeyExists(key);
	//		}

	//		public bool existField(string key, string field)
	//		{
	//			return this.db.HashExists(key, field);
	//		}


	//		public string GetData(string key)
	//		{
	//			return this.db.StringGet(key);
	//		}
	//		public bool SetData(string key, string val)
	//		{
	//			return this.db.StringSet(key, val);
	//		}
	//		public bool HSetData(string key, string field, string val)
	//		{
	//			return this.db.HashSet(key, field, val);
	//		}
	//		public string HGetData(string key, string field)
	//		{
	//			RedisValue val = this.db.HashGet(key, field);
	//			return val.ToString();
	//		}
	//		public Dictionary<string, string> HGetALLData(string key)
	//		{
	//			HashEntry[] entry = this.db.HashGetAll(key);
	//			Dictionary<string, string> entryDict = new Dictionary<string, string>();
	//			foreach (HashEntry ent in entry)
	//			{
	//				entryDict.Add(ent.Name.ToString(), ent.Value.ToString());
	//			}
	//			return entryDict;
	//		}
	//		public void Close()
	//		{
	//			this.redisConnection.Close();
	//		}
	//	}
	//}

//	namespace ModulePointSetting
//	{
//		public class LIDObject
//		{
//			public ModuleGroupList _mgList = new ModuleGroupList();
//			public unmappednameList _unmList = new unmappednameList();//unmapped pointnamelist
//			public Upperdevice _upperDevice = new Upperdevice();
//			public class unmappednameList
//			{
//				public List<Dictionary<string, string>> _unmappednamelist = new List<Dictionary<string, string>>();



//			}
//			public class Upperdevice
//			{
//				public string operSrvName;  //운영장치 name
//				public string operSrvIp;    // 운영장치 IP

//				public string gatewaySrvName1; //정보연계장치 name 1 
//				public string gatewaySrvIp1; //정보연계장치 ip 1
//				public string gatewaySrvName2; //정보연계장치 name 2
//				public string gatewaySrvIp2; //정보연계장치 ip 2

//				public string timesyncuse = "0"; //시각동기 실행
//				public string timesyncperiod; //주기
//				public string timesyncmethod; //시각동기 방법
//				public string sntp1ip; //SNTP 서버 1 IP Address
//				public string sntp2ip; //SNTP 서버 2 IP Address



//				public Upperdevice() // 최초 생성
//				{

//				}
//			}
//			public LIDObject(string dirroute)
//			{

//#if true
//				REDIS.Redis rd = new REDIS.Redis();
//				//string pointmap = "";
//				//REDIS rd = new Redis();
//				//bool flag = rd.init("127.0.0.1", 3);
//				bool flag = rd.init("127.0.0.1", 6379, 3);
//				//MDPointSetting
//				XmlDocument xmlDoc = new XmlDocument();

//				if (flag)
//				{
//					if (rd.searchKey("new_MDPointSetting"))
//					{
//						string temp = rd.GetData("new_MDPointSetting");
//						try
//						{
//							JObject tempjobject = JObject.Parse(temp);

//							if (tempjobject["Unmappednamelist"] != null)
//							{
//								string nJson = tempjobject["Unmappednamelist"].ToString();
//								_unmList = JsonConvert.DeserializeObject<unmappednameList>(nJson);
//							}
//							else
//							{

//							}
//							if (tempjobject["Mglist"] != null)
//							{
//								string sJson = tempjobject["Mglist"].ToString(); //List<IOModuleGroup>
//								_mgList = JsonConvert.DeserializeObject<ModuleGroupList>(sJson);
//							}
//							else
//							{
//								this._mgList = new ModuleGroupList();
//								MG dimg = new MG("DIModule");
//								_mgList.mglist.Add(dimg);
//								MG domg = new MG("DOModule");
//								_mgList.mglist.Add(domg);
//								MG aimg = new MG("AIModule");
//								_mgList.mglist.Add(aimg);
//								MG vomg = new MG("VOModule");
//								_mgList.mglist.Add(vomg);
//							}
//							if (tempjobject["UpperDevice"] != null)
//							{
//								string uJson = tempjobject["UpperDevice"].ToString();
//								_upperDevice = JsonConvert.DeserializeObject<Upperdevice>(uJson);
//							}
//							else
//							{

//							}



//						}
//						catch
//						{
//							this._mgList = new ModuleGroupList();
//							MG dimg = new MG("DIModule");
//							_mgList.mglist.Add(dimg);
//							MG domg = new MG("DOModule");
//							_mgList.mglist.Add(domg);
//							MG aimg = new MG("AIModule");
//							_mgList.mglist.Add(aimg);
//							MG vomg = new MG("VOModule");
//							_mgList.mglist.Add(vomg);


//							string nJson = JsonConvert.SerializeObject(_unmList);
//							string sJson = JsonConvert.SerializeObject(_mgList);
//							string uJson = JsonConvert.SerializeObject(_upperDevice);

//							JObject sjobject = JObject.Parse(sJson);
//							JObject njobject = JObject.Parse(nJson);
//							JObject ujobject = JObject.Parse(uJson);

//							JObject jobject = new JObject();
//							jobject.Add("Unmappednamelist", njobject);
//							jobject.Add("Mglist", sjobject);
//							jobject.Add("Upperdevice", ujobject);


//							string jsonString = jobject.ToString();



//							//파일로 저장
//							//File.WriteAllText(LID_CONF.FilePath + "//MDPoint.json", jsonString);
//							//redis에 저장
//							rd.SetData("MDPointSetting", jsonString);
//						}
//					}
//					else
//					{
//						this._mgList = new ModuleGroupList();
//						MG dimg = new MG("DIModule");
//						_mgList.mglist.Add(dimg);
//						MG domg = new MG("DOModule");
//						_mgList.mglist.Add(domg);
//						MG aimg = new MG("AIModule");
//						_mgList.mglist.Add(aimg);
//						MG vomg = new MG("VOModule");
//						_mgList.mglist.Add(vomg);


//						string nJson = JsonConvert.SerializeObject(_unmList);
//						string sJson = JsonConvert.SerializeObject(_mgList);
//						string uJson = JsonConvert.SerializeObject(_upperDevice);

//						JObject sjobject = JObject.Parse(sJson);
//						JObject njobject = JObject.Parse(nJson);
//						JObject ujobject = JObject.Parse(uJson);

//						JObject jobject = new JObject();
//						jobject.Add("Unmappednamelist", njobject);
//						jobject.Add("Mglist", sjobject);
//						jobject.Add("Upperdevice", ujobject);


//						string jsonString = jobject.ToString();
//						//redis에 저장
//						rd.SetData("MDPointSetting", jsonString);

//					}
//				}

//#else
//				//json이 있는지 확인 후 있으면 json에서 클래스 생성 : 없으면 클래스 생성및 json 저장
//				if (File.Exists(dirroute + "/MDPoint.json"))
//				{
//					//파일 읽기


//					string temp = File.ReadAllText(dirroute + "/MDPoint.json");



//					try
//					{
//						JObject tempjobject = JObject.Parse(temp);

//						if (tempjobject["Mglist"] != null)
//						{
//							string sJson = tempjobject["Mglist"].ToString();
//							_mgList = JsonConvert.DeserializeObject<ModuleGroupList>(sJson);
//						}

//					}
//					catch
//					{
//						this._mgList = new ModuleGroupList();
//						MG dimg = new MG("DIModule");
//						_mgList.mglist.Add(dimg);
//						MG domg = new MG("DOModule");
//						_mgList.mglist.Add(domg);
//						MG aimg = new MG("AIModule");
//						_mgList.mglist.Add(aimg);
//						MG vomg = new MG("VOModule");
//						_mgList.mglist.Add(vomg);


//						string nJson = JsonConvert.SerializeObject(_unmList);
//						string sJson = JsonConvert.SerializeObject(_mgList);

//						JObject sjobject = JObject.Parse(sJson);
//						JObject njobject = JObject.Parse(nJson);

//						JObject jobject = new JObject();
//						jobject.Add("Unmappednamelist", njobject);
//						jobject.Add("Mglist", sjobject);
//						string jsonString = jobject.ToString();

//						//파일로 저장
//						File.WriteAllText(dirroute + "//MDPoint.json", jsonString);

//					}

//					//json문자열을 모델로 변환
//					//string[] ee = sJson.Split('^');
//				}
//				else
//				{

//					MG dimg = new MG("DIModule");
//					_mgList.mglist.Add(dimg);
//					MG domg = new MG("DOModule");
//					_mgList.mglist.Add(domg);
//					MG aimg = new MG("AIModule");
//					_mgList.mglist.Add(aimg);
//					MG vomg = new MG("VOModule");
//					_mgList.mglist.Add(vomg);

//					string sJson = JsonConvert.SerializeObject(_mgList);
//					//파일로 저장
//					File.WriteAllText(dirroute + "//MDPoint.json", sJson);
//				}

//#endif

//				}

//			public class POINT
//			{
//				// 전체타입 공통 속성
//				public int status;
//				public string modulepoint = "";
//				public string Use = "1";
//				public string Reference = "";

//				//by mypark
//				public Dictionary<string, Tuple<string, string>> pointNameReferneceDict;
//				public Dictionary<string, string> FeedBackPoint;


//				public string ctlmodel = "";
//				public string mapPoint = "";
//				public string pointGroup = "";
//				public string LDevice = "";
//				public string name = "";
//				public string type = "";
//				public object value = 0;   //add bai

//				//Interlock 사용여부 (DI,DO)
//				public string interUse = "0";

//				// DI 속성
//				public string debounce = "16";
//				public string open_message = "열림";
//				public string close_message = "닫힘";




//				//public int dBounceTime= 0; //관련코드 삭제할것
//				public string statustext = "열림/닫힘";
//				public string offlinedefault = "0";


//				// DO_C 속성

//				public string holdtime = "500";

//				// DO_I 속성


//				// DO_H 속성
//				public string subtype = "single";
//				public string phy0 = "";
//				public string phy1 = "";

//				// AI,CT,PT,CTPT 공통속성

//				public string scale = "1.000000";
//				public string offset = "0.000000";
//				public string scope = "";

//				//AI 속성
//				public string signalkind = "0~1mA";

//				//CT,PT,CTPT 속성
//				public string signalstand = "0~5A(CT)";

//				public POINT()  //매개변수없는 생성자
//				{
//					pointNameReferneceDict = new Dictionary<string, Tuple<string, string>>();
//					FeedBackPoint = new Dictionary<string, string>();
//				}


//				public POINT(string modulepoint, string type)  //add module 시 최초 생성 point  
//				{
//					this.modulepoint = modulepoint; //ex)DI-1-1
//					this.type = type;




//					if (type == "AI")
//					{
//						this.scope = "mA";
//					}
//					else if (type == "CT")
//					{
//						this.scope = "A";
//					}
//					else if (type == "PT")
//					{
//						this.scope = "V";
//					}
//					else if (type == "CTPT")
//					{
//						this.scope = "kW";
//					}

//				}



//			}

//			public class MD
//			{

//				public int id;   // 1~20 //통신주소
//				public int pointcount; //DI 40개 DO 40개 AI 8개 CT 12개 PT 16개 CTPT24개 INTERLOCK 20 
//				public string name;    // ex) DI-1,DO-2,AI-3,CT-4,PT-5,CTPT-6  type-id
//				public string typename;   // DI,DO,CT,AI,PT,CTPT,DO_C,DO_I,DO_H 
//				public string gname; // DIModule,DOModule,AIModule 
//				public string description = ""; // description 사용x
//				public int phypointcount;
//				public int commStatus = 1;
//				public int install = 1;
//				public string[] ctratio = new string[4] { "1", "1", "1", "1" };
//				public string[] startingVoltage = new string[4] { "1", "1", "1", "1" };
//				public string[] ptratio = new string[4] { "1", "1", "1", "1" };
//				public string[] startingCurrent = new string[4] { "1", "1", "1", "1" };

//				Tuple<string, string> toggle = new Tuple<string, string>("", "");
//				public Dictionary<string, Tuple<string, string>> DualStatusNameReferneceDict = new Dictionary<string, Tuple<string, string>> { { "Toggle", new Tuple<string, string>("", "") }, { "Normal", new Tuple<string, string>("", "") } };
//				public List<POINT> list = new List<POINT>();





//				public MD() // 매개변수 없는 생성자
//				{
//				}
//				public MD(string name, string typename, string gname, int id, int pointcount, int phypointcount) // 최초 모듈 추가
//				{

//					this.id = id;  //통신주소
//					this.gname = gname;
//					this.name = name;  //이름(타입+숫자)
//					this.typename = typename;
//					this.pointcount = pointcount;
//					this.phypointcount = phypointcount;


//				}


//				public MD(string name, string typename, string gname, int id, int pointcount, int phypointcount, string[] ctratio, string[] ptratio, string[] stvoltage, string[] stcurrent) // DB에서 불러와서 모듈 추가
//				{
//					this.name = name;
//					this.typename = typename;
//					this.gname = gname;
//					this.id = id;
//					this.pointcount = pointcount;
//					this.phypointcount = phypointcount;
//					//this.ctratio = this.ctratio;


//				}




//			}
//			public class MG
//			{
//				public string groupname;
//				public List<MD> mdlist = new List<MD>();
//				public MG() //매개변수 없는 생성자
//				{

//				}
//				public MG(string groupname)
//				{
//					this.groupname = groupname;
//				}


//			}
//			public class ModuleGroupList
//			{
//				Dictionary<string, string> pointAttributeDict = new Dictionary<string, string>();



//				public List<MG> mglist = new List<MG>();


//			}
//		}
//	}

	namespace Control
    {
		public class REDIS_CONTROL_REQ
		{
			public string code;     // "REMOTE", "LOCAL", "INTERLOCK"
			public Int32 mod_type;  // "DO"
			public Int32 mod_no;    // 1
			public Int32 pnt_no;    // 1 ~ 40
			public string opcode;   // "SELECT", "OPERATE", "CANCEL";
			public Int32 value;
			public Int32 m_count;
			public Int64 m_state;
		}

		public class REDIS_CONTROL_RESP
		{
			public string resp;
		}

		public class REDIS_IOMOD_STATUS
		{
			public int install;
			public int comm_error;
			public int selectFlag;
			public int operateFlag;
			public long selectTs;      // FileTime Format, select 수신 시각
			public long operateTs;     // FileTime Format, operate 수신 시각
		}

		public class REDIS_CONTROL_STATUS
		{
			public int gSelectFlag;     // select 상태
			public int gOperateFlag;    // operate 상태
			public long gSelectTs;      // select 수신 시작(utc)
			public long gOperateTs;     // operate  수신 시작(utc)
			public REDIS_IOMOD_STATUS[] modstatus = new REDIS_IOMOD_STATUS[20];
		}
		//public class Control
		//{
		//	public REDIS_CONTROL_REQ redis_GetIoCtlData(ConnectionMultiplexer conn)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string result = db.ListLeftPop("IoControlQ");
		//		return (result == null) ? null : (REDIS_CONTROL_REQ)JsonConvert.DeserializeObject<REDIS_CONTROL_REQ>(result);
		//	}
		//	public long redis_PutIoCtlData(ConnectionMultiplexer conn, RQ_IO_CONTROL_CL ctl)
		//	{
		//		IDatabase db = conn.GetDatabase(0);

		//		string key = String.Format("{0}-{1}", ctl.st.info.mod_type, ctl.st.info.mod_no);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		if (result.IsNullOrEmpty)
		//		{
		//			Console.WriteLine("redis_PutIoCtlData, HashGet(IoModuleStatu, {0})", key);
		//			return -1;
		//		}
		//		REDIS_IOMOD_STATUS iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);

		//		REDIS_CONTROL_REQ req = new REDIS_CONTROL_REQ();
		//		switch (ctl.st.code)
		//		{
		//			case (int)RQ_CODE_ENUM.RQ_CODE_IO_CONTROL:
		//				req.code = "remote";
		//				break;
		//			case (int)RQ_CODE_ENUM.RQ_CODE_IO_LOC_CONTROL:
		//				req.code = "local";
		//				break;
		//			case (int)RQ_CODE_ENUM.RQ_CODE_IO_INTERLOCK:
		//				req.code = "interlock";
		//				break;
		//			default:
		//				return -1;
		//		}

		//		int res = 0;
		//		switch (ctl.st.info.code)
		//		{
		//			case (int)CONTROL_CODE.DIRECT_OPERATE:
		//				req.opcode = "direct";
		//				break;
		//			case (int)CONTROL_CODE.SELECT:
		//				req.opcode = "select";
		//				if (iost.comm_error != 0)
		//				{
		//					res = -1;
		//				}
		//				else if (iost.selectFlag != 0 || iost.operateFlag != 0)
		//				{
		//					res = -2;
		//				}
		//				break;
		//			case (int)CONTROL_CODE.OPERATE:
		//				if (iost.comm_error != 0)
		//				{
		//					res = -1;
		//				}
		//				else if (iost.selectFlag == 0 )
		//				{
		//					res = -2;
		//				}
		//				else if (iost.operateFlag != 0)
		//				{
		//					res = -3;
		//				}
		//				req.opcode = "operate";
		//				break;
		//			case (int)CONTROL_CODE.CANCEL:
		//				req.opcode = "cancel";
		//				break;
		//			default:
		//				return -3;
		//		}

		//		if (res < 0)
		//		{
		//			Console.WriteLine("redis_PutIoCtlData, result = {0} ", res);
		//			return res;
		//		}

		//		req.mod_type = ctl.st.info.mod_type;
		//		req.mod_no = ctl.st.info.mod_no;

		//		if (ctl.st.code == (int)RQ_CODE_ENUM.RQ_CODE_IO_INTERLOCK)
		//		{
		//			req.m_count = (int)ctl.st.m_count;
		//			req.m_state = 0;
		//			unsafe
		//			{
		//				for (int i = 0; i < ctl.st.m_count; i++)
		//				{
		//					if (ctl.st.mstate[i] != (byte)0) req.m_state |= (1 << i);
		//				}
		//			}
		//		}
		//		else
		//		{
		//			req.pnt_no = ctl.st.info.pnt_no;
		//			req.value = ctl.st.num.i;
		//			req.m_count = 0;
		//			req.m_state = 0;
		//		}

		//		//result = db.ListLeftPop("IoControlQ");
		//		string jstr = JsonConvert.SerializeObject(req);
		//		db.ListRightPush("IoControlQ", jstr);

		//		return 0;
		//	}
		//	//public long redis_PutIoCtlData(ConnectionMultiplexer conn, RQ_IO_CONTROL_CL ctl)
		//	//{
		//	//	REDIS_CONTROL_REQ req = new REDIS_CONTROL_REQ();
		//	//	switch (ctl.st.code)
		//	//             {
		//	//		case (int)RQ_CODE_ENUM.RQ_CODE_IO_CONTROL:
		//	//			req.code = "remote";
		//	//			break;
		//	//		case (int)RQ_CODE_ENUM.RQ_CODE_IO_LOC_CONTROL:
		//	//			req.code = "local";
		//	//			break;
		//	//		case (int)RQ_CODE_ENUM.RQ_CODE_IO_INTERLOCK:
		//	//			req.code = "interlock";
		//	//			break;
		//	//		default:
		//	//			return -1;
		//	//	}

		//	//	switch (ctl.st.info.code)
		//	//             {
		//	//		case (int)CONTROL_CODE.DIRECT_OPERATE:
		//	//			req.opcode = "direct";
		//	//			break;
		//	//		case (int)CONTROL_CODE.SELECT:
		//	//			req.opcode = "select";
		//	//			break;
		//	//		case (int)CONTROL_CODE.OPERATE:
		//	//			req.opcode = "operate";
		//	//			break;
		//	//		case (int)CONTROL_CODE.CANCEL:
		//	//			req.opcode = "cancel";
		//	//			break;
		//	//		default:
		//	//			return -1;
		//	//	}

		//	//	req.mod_type = ctl.st.info.mod_type;
		//	//	req.mod_no = ctl.st.info.mod_no;

		//	//	if (ctl.st.code == (int)RQ_CODE_ENUM.RQ_CODE_IO_INTERLOCK)
		//	//	{
		//	//		req.m_count = (int)ctl.st.m_count;
		//	//		req.m_state = 0;
		//	//		unsafe
		//	//		{
		//	//			for (int i = 0; i < ctl.st.m_count; i++)
		//	//			{
		//	//				if (ctl.st.mstate[i] != (byte)0) req.m_state |= (1 << i);
		//	//			}
		//	//		}
		//	//	}
		//	//	else
		//	//             {
		//	//		req.pnt_no = ctl.st.info.pnt_no;
		//	//		req.value = ctl.st.num.i;
		//	//		req.m_count = 0;
		//	//		req.m_state = 0;
		//	//	}

		//	//	IDatabase db = conn.GetDatabase(0);
		//	//	string result = db.ListLeftPop("IoControlQ");
		//	//	string jstr = JsonConvert.SerializeObject(req);
		//	//	return db.ListRightPush("IoControlQ", jstr);
		//	//}

		//	public void redis_SetIoModStatus(ConnectionMultiplexer conn, int mtype, int mindex, int install, int status)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		REDIS_IOMOD_STATUS iost = null;
		//		if (!result.IsNullOrEmpty)
		//		{
		//			iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//		}
		//		else
		//		{
		//			iost = new REDIS_IOMOD_STATUS();
		//		}
		//		iost.comm_error = status;
		//		iost.install = install;
		//		string jstr = JsonConvert.SerializeObject(iost);
		//		db.HashSet("IoModuleStatus", key, jstr);
		//	}
		//	// mtype : DI, DO, AI, ...
		//	public REDIS_IOMOD_STATUS redis_GetIoModStatus(ConnectionMultiplexer conn, int mtype, int mindex)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex); ;
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		return (result.IsNullOrEmpty) ? null : JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//	}

		//	public void redis_SelectSet(ConnectionMultiplexer conn, int mtype, int mindex, int status)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		REDIS_IOMOD_STATUS iost = null;
		//		if (!result.IsNullOrEmpty)
		//		{
		//			iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//			iost.selectFlag = status;
		//			iost.selectTs = DateTimeOffset.Now.ToUnixTimeSeconds();
		//			string jstr = JsonConvert.SerializeObject(iost);
		//			db.HashSet("IoModuleStatus", key, jstr);
		//			Console.WriteLine("redis_SelectSet, {0}-{1} = {2}", mtype, mindex, status);
		//		}
		//	}
		//	public void redis_OperateSet(ConnectionMultiplexer conn, int mtype, int mindex, int status)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		REDIS_IOMOD_STATUS iost = null;
		//		if (!result.IsNullOrEmpty)
		//		{
		//			iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//			iost.operateFlag = status;
		//			iost.operateTs = DateTimeOffset.Now.ToUnixTimeSeconds();
		//			string jstr = JsonConvert.SerializeObject(iost);
		//			db.HashSet("IoModuleStatus", key, jstr);
		//			Console.WriteLine("redis_OperateSet, {0}-{1} = {2}", mtype, mindex, status);
		//		}
		//	}

		//	public void redis_SelOprSet(ConnectionMultiplexer conn, int mtype, int mindex, int status)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		REDIS_IOMOD_STATUS iost = null;
		//		if (!result.IsNullOrEmpty)
		//		{
		//			iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//			if (status == 0)
		//			{
		//				iost.operateFlag = iost.selectFlag = status;
		//				iost.selectTs = iost.operateTs = 0;
		//			}
		//			else
  //                  {
		//				iost.operateFlag = iost.selectFlag = status;
		//				iost.selectTs = iost.operateTs = DateTimeOffset.Now.ToUnixTimeSeconds();
		//			}
		//			string jstr = JsonConvert.SerializeObject(iost);
		//			db.HashSet("IoModuleStatus", key, jstr);
		//			Console.WriteLine("redis_SelOprSet, {0}-{1} = {2}", mtype, mindex, status);
		//		}
		//	}

		//	public void redis_CheckSelOprTimer(ConnectionMultiplexer conn, int mtype, int mindex, int timer)
		//	{
		//		IDatabase db = conn.GetDatabase(0);
		//		string key = String.Format("{0}-{1}", mtype, mindex);
		//		RedisValue result = db.HashGet("IoModuleStatus", key);
		//		REDIS_IOMOD_STATUS iost = null;
		//		if (!result.IsNullOrEmpty)
		//		{
		//			iost = (REDIS_IOMOD_STATUS)JsonConvert.DeserializeObject<REDIS_IOMOD_STATUS>(result);
		//			if (iost.selectFlag > 0 && DateTimeOffset.Now.ToUnixTimeSeconds() - iost.selectTs > timer)
		//			{
		//				iost.selectFlag = 0;
		//				Console.WriteLine("Clear SelectFlag, {0}-{1}, {2}", mtype, mindex, DateTimeOffset.Now.ToUnixTimeSeconds() - iost.selectTs);
		//			}
		//			if (iost.operateFlag > 0 && DateTimeOffset.Now.ToUnixTimeSeconds() - iost.operateTs > timer)
		//			{
		//				iost.operateFlag = 0;
		//				Console.WriteLine("Clear OprFlag, {0}-{1}, {2}", mtype, mindex, DateTimeOffset.Now.ToUnixTimeSeconds() - iost.operateTs);
		//			}
		//			string jstr = JsonConvert.SerializeObject(iost);
		//			db.HashSet("IoModuleStatus", key, jstr);
		//		}
		//	}
		//}
	}
}
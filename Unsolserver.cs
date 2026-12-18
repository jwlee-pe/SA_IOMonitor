using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using Lid.GemsConverter;
using Lid.SharedMemory;
using Lid.Iom;

namespace IOMonitor
{
#if false
	//public static class IOComnm
	//{
	//	public static int getDstAddr(byte[] rxb)
	//	{
	//		return rxb[0];
	//	}

	//	public static int getSrcAddr(byte[] rxb)
	//	{
	//		return rxb[1];
	//	}

	//	public static int getControl(byte[] rxb)
	//	{
	//		return rxb[2];
	//	}

	//	public static int getOpcode(byte[] rxb)
	//	{
	//		return rxb[3];
	//	}

	//	public static int getDataLength(byte[] rxb)
	//	{
	//		return rxb[4] | rxb[5] << 8;
	//	}
	//}
#endif
	public class UnsolServer
	{
		DeviceList dl;
		SOEList sl;
		CommandList cl;
		DeviceInf[] devinf;
		int localport;
		int hId;
		Form1 mf;
		//
		Socket backup_socket;
		IPEndPoint backup_server;
		//
		byte seq = 0;

		//public UnsolServer(DeviceList dl, SOEList sl, CommandList cl, DeviceInf[] devinf)
		public UnsolServer(int hId, SOEList sl, CommandList cl, DeviceInf[] devinf, int localport, Form1 mf)
		{
			this.hId = hId;
			//this.dl = dl;
			this.sl = sl;
			this.cl = cl;
			this.devinf = devinf;
			this.localport = localport;
			//
			this.mf = mf;
		}

		private int getDstAddr(byte[] rxb)
		{
			return rxb[0];
		}

		private int getSrcAddr(byte[] rxb)
		{
			return rxb[1];
		}

		private int getControl(byte[] rxb)
		{
			return rxb[2];
		}

		private int getOpcode(byte[] rxb)
		{
			return rxb[3];
		}

		private int getDataLength(byte[] rxb)
		{
			return rxb[4] | rxb[5] << 8;
		}

		// 0:dst, 1:src, 2:ctl, 3:cmd, 4:len, 5~n: data
		byte[] CheckFrame(byte[] buf, int nr)
		{
			//if (buf[0] != this.hId)
			//{
			//	Console.WriteLine("Bad HID={0}", buf[0]);
			//	return null;
			//}

			int dlen = buf[4] | buf[5] << 8;
			if ((dlen + 6) != nr)
			{
				mf.LogMsg(String.Format("CheckFrame, Invalid Length, dlen = {0}, nr = {1}", dlen + 6, nr));
				return null;
			}
			else
			{
				byte[] data = new byte[dlen];
				Buffer.BlockCopy(buf, 6, data, 0, dlen);
				return data;
			}
		}

		int getDevIndex(int addr)
		{
			for (int i = 0; i < devinf.Length; i++)
			{
				if (devinf[i].set.addr == addr)
				{
					return i;
				}
			}

			return -1;
		}


		public int UnsolAckFrame(byte[] buf, int id, int control)
		{
			int i = 0;
			buf[i++] = (byte)id;
			buf[i++] = (byte)(this.hId + 101);
			buf[i++] = (byte)(control & 0xf);
			buf[i++] = (byte)0; // ack
			buf[i++] = 0;
			buf[i++] = 0;
			return i;
		}

		public byte[] GetDataField(byte[] rxb, int length)
		{
			byte[] data = new byte[length - 1];
			Buffer.BlockCopy(rxb, 5, data, 0, length - 1);
			return data;
		}

		//void pushStatusEventLogList(ConnectionMultiplexer conn, int modId, int pointId, int status, long ts, List<EVENTCONTEXT> ecList)
		//{
		//	foreach (EVENTCONTEXT econ in ecList)
		//	{
		//		EventProc.pushEventContext(conn, econ);
		//	}

		//}
#if flase
		//void addStatusEventLogList(ConnectionMultiplexer conn, int modId, int pointId, int status, long ts, List<EVENTCONTEXT> ecList)
		//{
		//	EVENTCONTEXT econ = new EVENTCONTEXT();
		//	econ.eventType = (int)EVENT.EVENT_TYPE.EVENT_TYPE_PROT;
		//	econ.eventItem = (int)EVENT.EVENT_ITEM.EVENT_POINT_ST;
		//	econ.eventStatus = status;
		//	econ.eventCreateTime = ts; // GemsConverter.GetFileTime();
		//	econ.eventPoint = "DI-" + (modId + 1).ToString() + "-" + (pointId + 1).ToString();
		//	string pointKey = "1-" + (modId + 1).ToString() + "-" + (pointId + 1).ToString();
		//	Dictionary<string, string> pntNameCDCDict = EventProc.getPointName(conn, pointKey);
		//	if (pntNameCDCDict.Count > 0)
		//	{
		//		econ.eventPosition = pntNameCDCDict["name"];
		//		econ.eventCDC = pntNameCDCDict["CDC"];
		//	}
		//	else
		//	{
		//		econ.eventPosition = "";
		//		econ.eventCDC = "";
		//	}
		//	econ.eventSource = "IOENGINE";
		//	ecList.Add(econ);

		//}
#endif

		public int SendToBackupServer(Socket sock, byte[] buf)
		{
			int res = 0;
			try
			{
				if (backup_server != null)
					res = sock.SendTo(buf, buf.Length, SocketFlags.None, backup_server);
			}
			catch (Exception e)
			{
				//Console.WriteLine("SendToBackupServer, Error on SendTo, e={0}", e.ToString());
				return -1;
			}
			return 0;
		}

		string GetModuleType(int opcode)
		{
			switch (opcode)
			{
				case 2:
					return "DI";
				case 4:
					return "D0";
				case 5:
					return "AI";
				case 6:
					return "CT";
				case 7:
					return "PT";
				case 8:
					return "CPT";
				default:
					return String.Format("({0})", opcode);
			}

		}

		void SendUnsolResponse(int id, int ix, int control, byte[] txb, EndPoint remote, Socket server)
		{
			// 2022-10-17
			devinf[ix].seq = control;
			IPEndPoint ip = (IPEndPoint)remote;
			int ethNum = (ip.Address.ToString().IndexOf("192.168.100") == 0) ? 0 : 1;
			devinf[ix].receptionTs[ethNum] = DateTimeOffset.Now.ToUnixTimeMilliseconds();
			int nw = UnsolAckFrame(txb, id, control);
			server.SendTo(txb, nw, SocketFlags.None, remote);
			//Console.WriteLine("Send ACK Frame {0}.{1}", remote.ToString(), ethNum);
		}
		public DateTime FromUnixMilliseconds(long unixMs)
		{
			DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			DateTime utcTime = epoch.AddMilliseconds(unixMs);
			DateTime localTime = utcTime.ToLocalTime();
			return localTime;
		}

		public void run()
		{
			// Bind() IPEndPoint multicastEP = new IPEndPoint(IPAddress.Parse("229.1.1.229"), 5500);
			IPEndPoint ipep = new IPEndPoint(IPAddress.Any, localport);
			Socket server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
			//IPAddress multicastIP = IPAddress.Parse("229.1.1.229");
			//UdpClient.JoinMulticastGroup(multicastIP);
			server.Bind(ipep);

			//// 멀티캐스트 그룹에 가입
			//IPAddress multicastIP = IPAddress.Parse("224.1.1.11");
			//server.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(multicastIP, IPAddress.Any));

			mf.LogMsg("Server Start");

			IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
			EndPoint remote = (EndPoint)(sender);

			byte[] rxb = new byte[1024];
			byte[] txb = new byte[256];

			// ReceiveFrom()
			while (true)
			{
				int nr = 0;
				try
				{
					nr = server.ReceiveFrom(rxb, ref remote);
				}
				catch (Exception e)
				{
					nr = 0;
					//Console.WriteLine("Error on UnsolServer, e={0}", e.ToString());
				}

				if (nr > 0)
				{
					try
					{
						// check hId, length
						byte[] data = CheckFrame(rxb, nr);
						if (data == null)
						{
							mf.LogMsg(String.Format("Invalid Unsol Frame, src id ={0}, cmd = {1}", rxb[1], rxb[2]));
							continue;
						}

						IPEndPoint r = (IPEndPoint)remote;
						//Console.WriteLine("Recv From {0}", remote.ToString());

						int id = getSrcAddr(rxb);
						int control = getControl(rxb) & 0xf;
						OPCODE opcode = (OPCODE)getOpcode(rxb);
						int length = getDataLength(rxb);
						//mf.LogMsg(String.Format("recv frame, id={0}, opcode={1}, length={2}", id, opcode, length));

						int ix = (id < 20) ? id : -1;

						//if (devinf[ix].seq == control)
						//{
						//	Console.WriteLine("Duplicate frame, ix={0}, seq={1}", ix, seq);
						//}
						bool changed = false;
						int os = 0, res = 0;
						byte iin = data[os++];
						devinf[ix].DecodeIIN(iin);

						//Console.WriteLine("recvfrom, id={0}, opcode={1}, remote={2}, control={3}", id, opcode, remote, control);
						// DI에 대해 unsol이 커져 있으면 unsol을 켠다
						if (devinf[ix].mtype == (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI)
						{
							if (devinf[ix].unsol_set_delay == 0 && (iin & (int)IIN.TIMEREQ) == 0 && (iin & (int)IIN.DBREQ) == 0 && (iin & (int)IIN.UNSOL) == 0)
							{
								devinf[ix].unsol = true;
								//devinf[ix].unsol_set_delay = 10;
								mf.LogMsg(String.Format("UNSOL enable, addr = {0:00}, mtype = {1}, IIN = {2:X}", devinf[ix].addr, (IO_MOD_TYPE_ENUM)devinf[ix].mtype, iin));
							}
						}

						switch (opcode)
						{
							case OPCODE.GET_MODINF:
								int mtype = rxb[7];
								int stype = rxb[8];
								//Console.WriteLine("==> Recv Module Info, id={0}, type={1}, subtype={2}", id, mtype, stype);
								mf.LogMsg(String.Format("==> Recv Module Info, id={0}, type={1}, subtype={2}", id, mtype, stype));
								devinf[ix].real_type = devinf[ix].mtype = mtype;
								devinf[ix].real_subtype = stype;
								res = 0;
								break;

							case OPCODE.DI_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI;
								//for (int i = 0; i < (int)MAX_DEF.DI_PNT_MAX; i++)
								//{
								//	shm.pushEvent((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI, ix, i, devinf[ix].data.st[i], (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								//}
								//Console.WriteLine("@@ DI dump ix = {0}", ix);
								// 프로토콜 v2.1 : Length 6(v2.0 이하) / 14(v2.1, Time Stamp 포함) 모두 처리 (2.3.3 S-1)
								long dumpTs = 0;
								List<string> dumpLog = new List<string>();
								res = devinf[ix].data.SetDIDump(data, os, iin, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc(), ref changed, ref dumpTs, dumpLog);
								if (res != 0)
								{
									mf.LogMsg(String.Format("DI Dump 길이 오류, id={0}, length={1}", id, length));
								}
								foreach (string msg in dumpLog)
								{
									mf.LogMsg(String.Format("id={0}, {1} ({2})", id, msg,
										(dumpTs > 0) ? FromUnixMilliseconds(dumpTs).ToString("yyyy-MM-dd HH:mm:ss:fff") : "-"));
								}
								if (changed || devinf[ix].dump_req)
								{
									devinf[ix].dump_req = false;
									//for (int i = 0; i < (int)MAX_DEF.DI_PNT_MAX; i++)
									//{
									//	shm.pushEvent((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI, ix, i, devinf[ix].data.st[i], (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
									//}
									//Console.WriteLine("di dump ");
									//devinf[ix].dumpStatus(shm);
									devinf[ix].dump_req = false;
								}
								devinf[ix].dumpTime = DateTime.Now;
								mf.UpdateDI((int)MAX_DEF.DI_PNT_MAX, devinf[ix].data.st, devinf[ix].data.qual, devinf[ix].data.ts);
								break;

							case OPCODE.DI_DUMP2:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI;
								res = devinf[ix].data.SetStatus2(data, os, (int)MAX_DEF.DI_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								if (devinf[ix].dump_req)
								{
									devinf[ix].dump_req = false;
									//for (int i = 0; i < (int)MAX_DEF.DI_PNT_MAX; i++)
									//{
									//	shm.pushEvent((int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DI, ix, i, devinf[ix].data.st[i], (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
									//}
									Console.WriteLine("di dump ");
									//devinf[ix].dumpStatus(shm);
								}
								//devinf[ix].dumpStatus(shm);
								devinf[ix].dumpTime = DateTime.Now;
								//Console.WriteLine("==> DI Status Dump, id={0}", id);
								break;

							case OPCODE.DO_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_DO;
								res = devinf[ix].data.SetStatus(data, os, (int)MAX_DEF.DO_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc(), ref changed);
								//devinf[ix].dumpStatus(shm);
								devinf[ix].dumpTime = DateTime.Now;
								mf.UpdateDO((int)MAX_DEF.DO_PNT_MAX, devinf[ix].data.st, devinf[ix].data.qual, devinf[ix].data.ts);
								break;

							case OPCODE.AI_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_AI;
								res = devinf[ix].data.SetAnalog(data, os, (int)MAX_DEF.AI_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								mf.UpdateAI((int)MAX_DEF.AI_PNT_MAX, devinf[ix].data.ai, devinf[ix].data.qual, devinf[ix].data.ts);
								//devinf[ix].dumpData(shm);
								devinf[ix].dumpTime = DateTime.Now;
								break;

							case OPCODE.CT_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CT;
								res = devinf[ix].data.SetAnalog(data, os, (int)MAX_DEF.CT_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								mf.UpdateCT((int)MAX_DEF.CT_PNT_MAX, devinf[ix].data.ai, devinf[ix].data.qual, devinf[ix].data.ts);
								//devinf[ix].dumpData(shm);
								devinf[ix].dumpTime = DateTime.Now;
								break;

							case OPCODE.PT_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_PT;
								res = devinf[ix].data.SetAnalog(data, os, (int)MAX_DEF.PT_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								mf.UpdatePT((int)MAX_DEF.PT_PNT_MAX, devinf[ix].data.ai, devinf[ix].data.qual, devinf[ix].data.ts);
								//devinf[ix].dumpData(shm);
								devinf[ix].dumpTime = DateTime.Now;
								break;

							case OPCODE.CPT_DUMP:
								devinf[ix].real_type = (int)IO_MOD_TYPE_ENUM.IO_MOD_TYPE_CPT;
								res = devinf[ix].data.SetAnalog(data, os, (int)MAX_DEF.CPT_PNT_MAX, (int)IO_QUALITY.IO_Q_GOOD, DateTime.Now.ToFileTimeUtc());
								mf.UpdateCPT((int)MAX_DEF.CPT_PNT_MAX, devinf[ix].data.ai, devinf[ix].data.qual, devinf[ix].data.ts);
								//devinf[ix].dumpData(shm);
								devinf[ix].dumpTime = DateTime.Now;
								break;

							case OPCODE.EVENT_DUMP:
								// 2022-10-17
								if (devinf[ix].seq != control)
								{
									SOE[] evtlist = devinf[ix].data.SetEvent(devinf[ix].set.addr, data, os);
									// logger로 인한 시간을 단축한다 
									if (evtlist != null)
									{
										SendUnsolResponse(id, ix, control, txb, remote, server);

										foreach (SOE soe in evtlist)
										{
											DateTime dt = FromUnixMilliseconds(soe.timeStamp);
											mf.LogMsg(String.Format("SOE, channel={0:00}, state={1}, time={2}, {3}", soe.channelId, soe.state, dt.ToString("yyyy-MM-dd HH:mm:ss:fff"), soe.disposition));
										}

										mf.UpdateDI((int)MAX_DEF.DI_PNT_MAX, devinf[ix].data.st, devinf[ix].data.qual, devinf[ix].data.ts);
									}

									
									devinf[ix].dumpTime = DateTime.Now;
									res = -1;
								}
								else
								{
									// 재전송 Event
									Console.WriteLine("재전송 Event, id = {0}, seq = {1}, length = {2}", ix, devinf[ix].seq, length);
									res = 0;
								}
								break;
						}

						if (res == 0)
						{
							// 2022-10-17
							devinf[ix].seq = control;

							IPEndPoint ip = (IPEndPoint)remote;
							int ethNum = (ip.Address.ToString().IndexOf("192.168.100") == 0) ? 0 : 1;
							devinf[ix].receptionTs[ethNum] = DateTimeOffset.Now.ToUnixTimeMilliseconds();
							int nw = UnsolAckFrame(txb, id, control);
							server.SendTo(txb, nw, SocketFlags.None, remote);
							//Console.WriteLine("Send ACK Frame {0}.{1}", remote.ToString(), ethNum);
						}
					}
					catch (Exception e)
					{

					}
				}
			}
		}
	}
}


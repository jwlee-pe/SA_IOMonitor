using Lid.GemsConverter;
//
using Lid.Iom;
using Lid.SharedMemory;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
//
//using log4net;
//using EVENTLOG;
//using StackExchange.Redis;
//using Newtonsoft.Json;
//using Lid.Control;
//using Newtonsoft.Json.Linq;

namespace IOMonitor
{
    public class IOserver
    {
        CommandList cl;
        LogTextList lt;
        DeviceList devlist;
        DeviceInf[] devinf;
        //DeviceSetting[] devset;
        Socket socket;
        int hId;
        int remoteport;
        int selectedDoPnt, interval, intervalCnt;
        //
        Form1 mf;

        public IOserver(int hId, CommandList cl, DeviceList devlist, DeviceInf[] dinf, int remoteport, Form1 mf)
        {
            this.hId = hId;
            this.cl = cl;
            this.devlist = devlist;
            this.devinf = dinf;
            //this.devset = dset;
            this.remoteport = remoteport;
            //
            this.mf = mf;
            this.selectedDoPnt = 0;
            this.intervalCnt = 100;
            this.interval = 5000;
        }

        byte[] _data = new byte[255];
        byte[] receiveddata = new byte[255];

        byte get_control(int id)
        {
            return 0;
        }


        // hid는 101, 102로 호풀된다 
        public int req_frame(byte[] buf, Command cmd)
        {
            int i = 0;

            if (cmd.opcode == (int)OPCODE.TIMESYNCH)
            {
                buf[i++] = (byte)cmd.addr;
                buf[i++] = (byte)(this.hId + 101);
                buf[i++] = (byte)cmd.seq;
                buf[i++] = (byte)cmd.opcode;
                buf[i++] = 8; // length 
                buf[i++] = 0; // length 
                long utc = GemsConverter.GetUtcTimeMs();
                GemsConverter.putInt64(buf, ref i, utc);
            }
            else
            {
                buf[i++] = (byte)cmd.addr;
                buf[i++] = (byte)(this.hId + 101);
                buf[i++] = (byte)cmd.seq;
                buf[i++] = (byte)cmd.opcode;
                if (cmd.data != null)
                {
                    buf[i++] = (byte)cmd.data.Length;
                    buf[i++] = (byte)(cmd.data.Length >> 8);
                    Buffer.BlockCopy(cmd.data, 0, buf, i, cmd.data.Length);
                    i += cmd.data.Length;
                }
                else
                {
                    buf[i++] = 0;
                    buf[i++] = 0;
                }
            }
            return i;
        }



        private IPEndPoint getDestEP(int id, int port, int ifno)
        {
            string ip = String.Format("192.168.{0}.{1}", 100 + ifno, id + 1);
            return new IPEndPoint(IPAddress.Parse(ip), port);
        }


        public byte[] CheckRecvFrame(byte[] rxb, int n, ref int id, ref int seq, ref int opcode)
        {
            // 수신프레임 길이 = data length + 4
            int dlen = getDataLength(rxb);
            if ((dlen + 6) != n)
            {
                return null;
            }

            id = getSrcAddr(rxb);
            seq = getControl(rxb);
            opcode = getOpcode(rxb);

            byte[] data = new byte[dlen];
            Buffer.BlockCopy(rxb, 6, data, 0, dlen);

            return data;
        }


        // Response Frame의 무결성 검사
        public byte[] CheckFrame(byte[] txb, byte[] rxb, int nr)
        {
            if (txb[0] != rxb[0])
            {
                return null;
            }

            if ((txb[1] & 0xf) != (rxb[1] & 0xf))
            {
                return null;
            }

            int dlen = rxb[3];
            if ((dlen + 4) != nr)
            {
                return null;
            }

            byte[] data = new byte[dlen];
            Buffer.BlockCopy(rxb, 4, data, 0, dlen);

            return data;
        }


        int sendFrame(Command cmd, Socket sock, int ifnum)
        {
            int res;
            byte[] txb = new byte[1096];

            devinf[cmd.ix].sendTs = DateTimeOffset.Now.ToUnixTimeMilliseconds(); //Environment.TickCount;
            devinf[cmd.ix].opcode = cmd.opcode;

            IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
            EndPoint remote = (EndPoint)(sender);
            int nw = req_frame(txb, cmd);

            try
            {
                //byte[] info = new byte[2];
                //byte[] outval = new byte[2000];
                //client.IOControl(IOControlCode.DataToRead, info, outval);
                //res = sock.SendTo(txb, nw, SocketFlags.None, devinf[cmd.ix].ep[ifnum]);
                res = sock.SendTo(txb, nw, SocketFlags.None, devinf[cmd.ix].ep[ifnum]);
            }
            catch (Exception e)
            {
                Console.WriteLine("Polling, Error on SendTo, e={0}", e.ToString());
                return -1;
            }

            return res;
        }


        DeviceInf findDeviceInf(int id)
        {
            for (int i = 0; i < devinf.Length; i++)
            {
                if (devinf[i].set.addr == id)
                    return devinf[i];
            }

            return null;
        }

        string GetOpcodeStr(int opcode)
        {
            //switch (opcode)
            //{
            //    case (int)OPCODE.SELECT:
            //        return "SELECT";
            //    case (int)OPCODE.OPERATE:
            //        return "OPERATE";
            //    case (int)OPCODE.DIRECT_OPERATE:
            //        return "DIRECT_OPERATE";
            //    case (int)OPCODE.TIMESYNCH:
            //        return "TIMESYNCH";
            //    case (int)OPCODE.DB_DOWNLOAD:
            //        return "DB_DOWNLOAD";
            //    case (int)OPCODE.DB_UPLOAD:
            //        return "DB_UPLOAD";
            //    case (int)OPCODE.GET_MODINF:
            //        return "GET_MODINF";
            //    case (int)OPCODE.UNSOL_CTL:
            //        return "UNSOL_CTL";
            //    default:
            //        return String.Format("{0}", opcode);
            //}
            return String.Format("{0}", (OPCODE)opcode);
        }

        void RecvRun()
        {
            Console.WriteLine("RecvRun start");
            while (true)
            {
                recvFrame(socket);
            }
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

        int recvFrame(Socket sock)
        {
            byte[] rxb = new byte[256];
            int nr = 0, ifnum = 0, res = -1;
            IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
            EndPoint remote = (EndPoint)(sender);

            try
            {
                nr = sock.ReceiveFrom(rxb, ref remote);
            }
            catch (Exception e)
            {
                return res;
            }


            if (nr > 0)
            {
                int addr = 0, seq = 0, opcode = 0;


                byte[] data = CheckRecvFrame(rxb, nr, ref addr, ref seq, ref opcode);
                if (data != null)
                {
                    DeviceInf dinf = findDeviceInf(addr);
                    if (dinf == null)
                    {
                        return res;
                    }

                    if (dinf.seq != seq)
                    {
                        Console.WriteLine("seq. not matched, rseq = {0} - last seq = {1}", seq, dinf.seq);
                        return res;
                    }

                    int rcmd = getOpcode(rxb);
                    int os = 0;
                    int iin = data[os++];

                    dinf.DecodeIIN(iin);
                    dinf.receptionTs[ifnum] = DateTimeOffset.Now.ToUnixTimeMilliseconds();

                    // read module setting
                    if (rcmd == (int)OPCODE.GET_MODINF && dinf.opcode == (int)OPCODE.GET_MODINF)
                    {
                        dinf.SetModInF(data, os);
                        dinf.mod_probe = false;
                        res = 0;
                    }
                    // ack 
                    else if (rcmd == (int)OPCODE.ACK)
                    {
                        Console.WriteLine(String.Format("ACK, opcode = {0}, addr = {1:00}, mtype = {2}", GetOpcodeStr(dinf.opcode), dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));

                        dinf.nack_code = 0;
                        if (dinf.opcode == (int)OPCODE.DB_DOWNLOAD)
                        {
                            // clear db download
                            // 2022-11-1, Application 재시작 시 db를 새로 내린다
                            dinf.restart_dbreq = dinf.db_req = false;
                            dinf.unsol = true;
                            dinf.dump_req = true;
                            Console.WriteLine(String.Format("--> ACK for download db, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        }
                        else if (dinf.opcode == (int)OPCODE.UNSOL_CTL)
                        {
                            dinf.unsol = false;   // clear unsol. req. flag
                            Console.WriteLine(String.Format("--> ACK for unsol enable, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                            // celar comm. error
                            //shm.setComError(dinf.mtype, dinf.morder, 0);
                        }
                        else if (dinf.opcode == (int)OPCODE.TIMESYNCH)
                        {
                            // 2022-11-1, Application 재시작 시 time sync를 내린다
                            dinf.restart_tsync_req = dinf.tsync_req = false; // clear time synch req. flag
                            Console.WriteLine(String.Format("--> ACK for time synch., add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        }
                        else if (dinf.opcode == (int)OPCODE.SELECT)
                        {
                            Console.WriteLine(String.Format("--> ACK for SELECT, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
#if true
                            // select ACK를 수신하면 selectFlag를 켠다
                            //lidctl.redis_SelectSet(connection, dinf.lastCtlReq.mod_type, dinf.lastCtlReq.mod_no, 1);
#else
                            Command operate = new Command(dinf.ix, dinf.addr, dinf.seq, (int)OPCODE.OPERATE, dinf.cmdbuf);
                            cl.Push(operate);
#endif
                        }
                        else if (dinf.opcode == (int)OPCODE.OPERATE)
                        {
                            Console.WriteLine(String.Format("--> ACK for OPERATE, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
#if true                                
                            if (dinf.lastCtlReq != null)
                            {
                                //lidctl.redis_SelOprSet(connection, dinf.lastCtlReq.mod_type, dinf.lastCtlReq.mod_no, 0);
                                dinf.lastCtlReq = null;
                            }
#endif
                        }
                        else if (dinf.opcode == (int)OPCODE.DIRECT_OPERATE)
                        {
                            Console.WriteLine(String.Format("--> ACK for DIRECT_OPERATE, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
#if true                                
                            if (dinf.lastCtlReq != null)
                            {
                                //lidctl.redis_SelOprSet(connection, dinf.lastCtlReq.mod_type, dinf.lastCtlReq.mod_no, 0);
                                dinf.lastCtlReq = null;
                            }
#endif
                        }
                        else if (dinf.opcode == (int)OPCODE.CANCEL)
                        {
                            Console.WriteLine(String.Format("--> ACK for CANCEL, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
#if true
                            if (dinf.lastCtlReq != null)
                            {
                                //lidctl.redis_SelOprSet(connection, dinf.lastCtlReq.mod_type, dinf.lastCtlReq.mod_no, 0);
                                dinf.lastCtlReq = null;
                            }
#endif
                        }
                        else if (dinf.opcode == (int)OPCODE.DB_DOWNLOAD_TAP)
                        {
                            // clear db download tap
                            // 2022-11-1, Application 재시작 시 db를 새로 내린다
                            dinf.restart_dbreq_tap = false;
                            Console.WriteLine(String.Format("--> ACK for download db, add={0}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        }
                    }
                    else
                    {
                        dinf.nack_code = data[os++];
                        Console.WriteLine(String.Format("--> NACK,  opcode={1}, code={2}, addr={3}, mtype={4}", addr, dinf.opcode, dinf.nack_code, dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        if (dinf.opcode == (int)OPCODE.SELECT || dinf.opcode == (int)OPCODE.OPERATE)
                        {
                            //lidctl.redis_SelOprSet(connection, dinf.lastCtlReq.mod_type, dinf.lastCtlReq.mod_no, 0);
                            dinf.lastCtlReq = null;
                        }
                    }
                    res = 0;

                    dinf.sendTs = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                }
            }

            return res;
        }

        public void multictrl1()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multido1_req = true;
        }

        public void multictrl2()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multido2_req = true;
        }

        public void multictrl3()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multido3_req = true;
        }

        public void multictrl4()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multido4_req = true;
        }
        public void multictrl5()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multido5_req = true;
        }
        public void multictrlCancel()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.multidoCancel_req = true;
        }
        public void testDBDownload()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.restart_test_dbreq = true;
        }
        public void testDBDownload2()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.restart_test_dbreq2 = true;
        }
        public void testDBDownload3()
        {
          DeviceInf dinf = findDeviceInf(16);
          dinf.restart_test_dbreq3 = true;
        }
    public void doAllOff()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.doOff_req = true;
        }
        public void doAllOn()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.doOn_req = true;
        }

        public void modProbe()
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.mod_probe = true;
        }
        public void runTestDo(int pntNo, int code)
        {
            DeviceInf dinf = findDeviceInf(16);
            dinf.testDoPntNo = pntNo;
            dinf.testDoPntVal = code;
            dinf.ctrl_req = true;
        }

        public void setSelDoPnt(int pntNo)
        {
          this.selectedDoPnt = pntNo;
        }

        public void setIntervalCnt(int cnt)
        {
          this.intervalCnt = cnt;
        }

        public void setInterval(int interval)
        {
          this.interval = interval;
        }

    public void run()
        {
            int nack_code = 0, ifnum = 0;
            // 제어는 10ms 단위로 검사한다,  장치관리 주기는 100m 로 한다 
            int schTimer = 0, iom_run = 0;
            Command cmd = null;

            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.DontFragment = true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
                return;
            }

            Thread rcv = new Thread(new ThreadStart(RecvRun));
            rcv.IsBackground = true;
            rcv.Start();

            Console.WriteLine("Server Start");

            IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
            EndPoint remote = (EndPoint)(sender);
#if TEST
            long testInterval1 = DateTimeOffset.Now.ToUnixTimeMilliseconds() + 10000;
            long testInterval2 = DateTimeOffset.Now.ToUnixTimeMilliseconds() + 15000;
            int lastpos = 0;
            int lastopr = 0;
            int laststat = 0;
            float lastct = 1;
            float lastcpt = 100;
#endif

            while (true)
            {
                // 10
                Thread.Sleep(10);

                if (++schTimer >= 10)
                {
                    iom_run = 1;
                    schTimer = 0;
                }

                if (iom_run == 0)
                {
                    continue;
                }

                for (int i = 0; i < devinf.Length; i++)
                {
                    // response 를 받을때 까지 new frame보내지 않는다
                    long diff = DateTimeOffset.Now.ToUnixTimeMilliseconds() - devinf[i].sendTs;
                    if (diff < 1000)
                    {
                        continue;
                    }

                    DeviceInf dinf = devinf[i];

                    // 2023-6-16, 1시간 마다 시간동기 한다 
                    diff = DateTimeOffset.Now.ToUnixTimeSeconds() - devinf[i].last_tsync;
                    if (diff > 3600 && !dinf.restart_tsync_req)
                    {
                        mf.LogMsg(String.Format("Periodic Time Synch, id={0}, type={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        dinf.restart_tsync_req = true;
                    }

#if true
                    // 현재 시간과 frame 수신 시간 차이 계산 (msec)
                    long _backupTs = dinf.receptionBackupTs;
                    long _ts = (dinf.receptionTs[0] > dinf.receptionTs[1]) ? dinf.receptionTs[0] : dinf.receptionTs[1];
                    long _now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                    long _elapIo = (_now - _ts);
                    long _elapBackup = (_now - _backupTs);
#else
					DateTime now = DateTime.Now;
					double elap = now.Subtract(dinf.dumpTime).TotalSeconds;
#endif
                    // _elapIo > Timeout Limit 이면 Comm Error를 1로 한다 
                    if (_elapIo > 5000)
                    {
                        ////IO_MOD_CL modst = shm.getIoModStatus(dinf.mtype, dinf.set.memIndex + 1);
                        //if (modst.st.comm_error == 0)
                        //{
                        //    modst.st.install = 1;
                        //    modst.st.comm_error = 1;
                        //    // shared memeory module status 갱신
                        //    //shm.setIoModStatus(dinf.mtype, dinf.set.memIndex + 1, modst);
                        //    // redis module status 갱신
                        //    //lidctl.redis_SetIoModStatus(connection, dinf.mtype, dinf.set.memIndex + 1, modst.st.install, modst.st.comm_error);
                        //    // 이벤트 발생(모듈 offline)
                        //    //pushModStatusEvent(connection, (int)dinf.set.type, dinf.set.memIndex, 1);
                        //}
                        //// IO Module과 Backupserver 모두 이상이면 Point Quality를 OFFLINE로 한다 -> shared memory point quality를 offline으로 변경
                        //if (_elapBackup > 5000 && dinf.commfail == false)
                        //{
                        //    Console.WriteLine(String.Format("Module Timeout Error, id={0}, type={1}, memIndex={2}", dinf.addr, dinf.set.type, dinf.set.memIndex));
                        //    // Qual 변동 발생
                        //    dinf.data.setQuality(dinf.set.n_point, (int)IO_QUALITY.IO_Q_OFFLINE, DateTime.Now.ToFileTimeUtc());
                        //    //dinf.dumpStatus(shm);
                        //    dinf.commfail = true;
                        //    dinf.dump_req = true; // 통신실패 후 복귀 시 dump 처리
                        //}
                    }
                    else
                    {
                        //IO_MOD_CL modst = shm.getIoModStatus(dinf.mtype, dinf.set.memIndex + 1);
                        //// 통신 복구 조건 강화 -> 초기화 절차가 모든 끝나면 online으로 한다 
                        //if (modst.st.comm_error == 1 && !dinf.tsync_req && !dinf.db_req && !dinf.unsol)
                        //{
                        //    //Console.WriteLine("Return from Timeout, id={0}", dinf.addr, dinf.set.type);
                        //    Console.WriteLine(String.Format("Return from Timeout, id={0}, type={1}", dinf.addr, dinf.set.type));

                        //    modst.st.install = 1;
                        //    modst.st.comm_error = 0;
                        //    // shared memory module status 상태 복구
                        //    shm.setIoModStatus(dinf.mtype, dinf.set.memIndex + 1, modst);
                        //    // redis module 상태 복구
                        //    lidctl.redis_SetIoModStatus(connection, dinf.mtype, dinf.set.memIndex + 1, modst.st.install, modst.st.comm_error);
                        //    // 이벤트 발생(모듈 online)
                        //    pushModStatusEvent(connection, (int)dinf.set.type, dinf.set.memIndex, 0);
                        //    dinf.commfail = false;

                        //    // 상태 복구
                        //    if (devlist.list[i].subtype == LMOD_SUBTYPE.SCP)
                        //    {
                        //        InterLockControl(i, devinf[i]);
                        //    }
                        //}
                    }

                    cmd = null;
                    // 2022-11-1, IOengine이 재시작거나 모듈이 재시작 되면 db를 내린다 
                    if (dinf.tsync_req || (dinf.restart_tsync_req && (dinf.receptionTs[0] > 0 || dinf.receptionTs[1] > 0)))
                    {
                        dinf.last_tsync = DateTimeOffset.Now.ToUnixTimeSeconds();
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.TIMESYNCH, null);
                        //Console.WriteLine("<-- Time synch, addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- Time synch, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                        // POR 이므로 통신상태를 fail로 한다 -> POR 후 통신 에러 검출한다(2023-6)
                        //dinf.commfail = true;
                    }
                    else if (dinf.mod_probe)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.GET_MODINF, null);
                        //Console.WriteLine("<-- probe module, addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- probe module, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    // 2022-11-1, IOengine이 재시작거나 모듈이 재시작 되면 db를 내린다 
                    else if (dinf.db_req || ((dinf.restart_dbreq) && (dinf.receptionTs[0] > 0 || dinf.receptionTs[1] > 0)))
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DB_DOWNLOAD, null);
                        cmd.data = dinf.set.ToBuf((int)dinf.real_type, 0);
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- DB send(db_req), addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.unsol)
                    {
                        if (dinf.unsol_set_delay == 0)
                        {
                            int ix = 0;
                            cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.UNSOL_CTL, null);
                            byte[] unsol = new byte[3];
                            unsol[ix++] = 1;
                            GemsConverter.putUInt16(unsol, ref ix, 1000);
                            cmd.data = unsol;
                            //Console.WriteLine("<-- Enable Unsol, addr = {0}.{1}", dinf.addr, dinf.seq);
                            mf.LogMsg(String.Format("<-- Enable Unsol, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                            dinf.unsol_set_delay = 10;
                        }
                        else
                        {
                            dinf.unsol_set_delay--;
                        }
                    }
                    else if ((dinf.restart_dbreq_tap) && (dinf.receptionTs[0] > 0 || dinf.receptionTs[1] > 0))
                    {
                      cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DB_DOWNLOAD_TAP, null);
                      cmd.data = dinf.set.ToBuf((int)dinf.real_type, 1);
                      //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                      mf.LogMsg(String.Format("<-- DB send(db_req), addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    //else if ((dinf.multido1_req) && (dinf.receptionTs[0] > 0 || dinf.receptionTs[1] > 0))
                    else if (dinf.multido1_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 1);
                        dinf.multido1_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.multido2_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 2);
                        dinf.multido2_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.multido3_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 3);
                        dinf.multido3_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.multido4_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 4);
                        dinf.multido4_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.multido5_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 6);
                        dinf.multido5_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.multidoCancel_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.CANCEL, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 5);
                        dinf.multidoCancel_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- multi do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.ctrl_req)
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_OPERATE, null);
                        cmd.data = dinf.set.ToBuf3((int)dinf.real_type, dinf.real_subtype, 0, dinf.testDoPntNo, dinf.testDoPntVal);
                        dinf.ctrl_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- do request, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.restart_test_dbreq)   // latch db
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DB_DOWNLOAD, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 7);
                        dinf.restart_test_dbreq = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- DB send(db_req), addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.restart_test_dbreq2)  // latch, pulse 혼합DB
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DB_DOWNLOAD, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 8);
                        dinf.restart_test_dbreq2 = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- DB send(db_req), addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.restart_test_dbreq3)  // latch, pulse 혼합DB
                    {
                      cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DB_DOWNLOAD, null);
                      cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 11);
                      dinf.restart_test_dbreq3 = false;
                      //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                      mf.LogMsg(String.Format("<-- DB send(db_req), addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.doOff_req)  // All DO Off
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 9);
                        dinf.doOff_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- DO all OFF, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }
                    else if (dinf.doOn_req)  // All DO ON
                    {
                        cmd = new Command(i, dinf.addr, dinf.GetSeq(), (int)OPCODE.DIRECT_MULTI, null);
                        cmd.data = dinf.set.ToBuf2((int)dinf.real_type, dinf.real_subtype, 10);
                        dinf.doOn_req = false;
                        //Console.WriteLine("<-- DB send(db_req), addr = {0}.{1}", dinf.addr, dinf.seq);
                        mf.LogMsg(String.Format("<-- DO all ON, addr = {0:00}, mtype={1}", dinf.addr, (IO_MOD_TYPE_ENUM)dinf.mtype));
                    }

                    if (cmd != null)
                    {
                        ifnum = dinf.getIfNum();
                        // db, time synch, 
                        sendFrame(cmd, socket, ifnum);
                    }
                }
            }
        }
   }
}
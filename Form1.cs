using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using Lid.SharedMemory;

namespace IOMonitor
{
	public partial class Form1 : Form
	{
		private string currentLogFile = "";
		public Thread unsol_thread;
		public Thread iom_thread;

		public static DeviceInf[] devinf;
		public static DeviceList devlist = new DeviceList();
		public static CommandList cl = new CommandList();
		public static SOEList soeList = new SOEList();
		public static int localport = 9600, remoteport = 9500;
		public int testDoFlag = 0;
		public int testDOPnt = 0;
		public int testDOCode = 0;
		public int testDOMaxPnt = 40;
		public int testDoType = 0;
		public int testIntervalDoCnt = 0;

		System.Windows.Forms.Timer testDoTimer = new System.Windows.Forms.Timer();

		// 통신 설정 ([NET] 섹션)
		public const string IniPath = ".\\iomonitor.ini";
		public NetConfig netCfg;
		private bool commStarted = false;		// [시작] 후 true
		private bool commTcp = false;			// 시작한 통신 방식이 TCP 이면 true
		private TcpServer tcpServer;

		private void IOserverHandle(Object obj)
		{
			int hId = 0;
			Console.WriteLine(String.Format("hid = {0}", hId));
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.run();
		}

		private void UnsolServerHandle(Object obj)
		{
			int hId = 0;
			UnsolServer unsolsvr = new UnsolServer(hId, soeList, cl, devinf, localport, this);
			unsolsvr.run();
		}

		public void LogMsg(string s) 
		{
			// 시간 기반 로그 파일명 생성
			string logDir = ".";
			string logFileName = $"IO-{DateTime.Now:yyyy-MM-dd-HH}.log";
			string logFilePath = Path.Combine(logDir, logFileName);

			try
			{
				// 파일이 바뀌면 갱신
				if (currentLogFile != logFilePath)
				{
					currentLogFile = logFilePath;
				}

				// 로그 내용
				string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]  {s}";

				// 파일에 로그 추가
				File.AppendAllText(currentLogFile, logLine + Environment.NewLine);
			}
			catch (Exception ex)
			{
				// 파일 쓰기 실패 시 예외 처리
				Console.WriteLine($"Log write error: {ex.Message}");
			}

			if (listBox1.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					listBox1.Items.Insert(0, s);
				}));
			}
			else
			{
				//listBox1.Items.Add(s);
				listBox1.Items.Insert(0, s);
			}
		}

		private void updateAI_Channel(int n, float[] value, byte[] qual, long[] ts)
		{
			for (int i=0; i<n; i++) {
				gridAI.Rows[i].Cells[0].Value = String.Format("AI Channel-{0}", i + 1);
				gridAI.Rows[i].Cells[1].Value = String.Format("{0}", value[i]);
				gridAI.Rows[i].Cells[2].Value = String.Format("{0}", qual[i]);
				DateTime dt = DateTime.FromFileTime(ts[i]);
				gridAI.Rows[i].Cells[3].Value = String.Format("{0}", dt.ToString());
			}
		}

		public void UpdateAI(int n, float[] value, byte[] qual, long[] ts)
		{
			if (gridAI.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updateAI_Channel(n, value, qual, ts);
				}));				
			}
			else
			{
				updateAI_Channel(n, value, qual, ts);
			}
		}

		private void updateCT_Channel(int n, float[] value, byte[] qual, long[] ts, DataGridView grid)
		{
			string[] chName =
			{
				"CT-1-1",
				"CT-1-2",
				"CT-1-3",
				"CT-2-1",
				"CT-2-2",
				"CT-2-3",
				"CT-3-1",
				"CT-3-2",
				"CT-3-3",
				"CT-4-1",
				"CT-4-2",
				"CT-4-3",
			};
			for (int i = 0; i < n; i++)
			{
				grid.Rows[i].Cells[0].Value = String.Format("{0}", chName[i]);
				grid.Rows[i].Cells[1].Value = String.Format("{0}", value[i]);
				grid.Rows[i].Cells[2].Value = String.Format("{0}", qual[i]);
				DateTime dt = DateTime.FromFileTime(ts[i]);
				grid.Rows[i].Cells[3].Value = String.Format("{0}", dt.ToString());
			}
		}
		public void UpdateCT(int n, float[] value, byte[] qual, long[] ts)
		{
			if (gridCT.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updateCT_Channel(n, value, qual, ts, gridCT);
				}));
			}
			else
			{
				updateCT_Channel(n, value, qual, ts, gridCT);
			}
		}

		private void updatePT_Channel(int n, float[] value, byte[] qual, long[] ts, DataGridView grid)
		{
			string[] chName =
			{
				"Freq-1",
				"PT-1-1",
				"PT-1-2",
				"PT-1-3",
				"Freq-2",
				"PT-2-1",
				"PT-2-2",
				"PT-2-3",
				"Freq-3",
				"PT-3-1",
				"PT-3-2",
				"PT-3-3",
				"Freq-4",
				"PT-4-1",
				"PT-4-2",
				"PT-4-3",
			};
			for (int i = 0; i < n; i++)
			{
				grid.Rows[i].Cells[0].Value = String.Format("{0}", chName[i]);
				grid.Rows[i].Cells[1].Value = String.Format("{0}", value[i]);
				grid.Rows[i].Cells[2].Value = String.Format("{0}", qual[i]);
				DateTime dt = DateTime.FromFileTime(ts[i]);
				grid.Rows[i].Cells[3].Value = String.Format("{0}", dt.ToString());
			}
		}

		public void UpdatePT(int n, float[] value, byte[] qual, long[] ts)
		{
			if (gridPT.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updatePT_Channel(n, value, qual, ts, gridPT);
				}));
			}
			else
			{
				updatePT_Channel(n, value, qual, ts, gridPT);
			}
		}


		private void updateCPT_Channel(int n, float[] value, byte[] qual, long[] ts, DataGridView gird)
		{
			DateTime dt;
            //string[] chName =
            //{
            //	"Freq-1",
            //	"PT-1-1",
            //	"PT-1-2",
            //	"PT-1-3",
            //	"CT-1-1",
            //	"CT-1-2",
            //	"CT-1-3",
            //	"P-1",
            //	"Q-1",
            //	"S-1",
            //	"PF-2",
            //	"Freq-2",
            //	"PT-2-1",
            //	"PT-2-2",
            //	"PT-2-3",
            //	"CT-2-1",
            //	"CT-2-2",
            //	"CT-2-3",
            //	"P-2",
            //	"Q-2",
            //	"S-2",
            //	"PF-2",
            //};
            string[] chName =
            {
                "CT-1-1",
                "CT-1-2",
                "CT-1-3",
				"PT-1-1",
				"PT-1-2",
				"PT-1-3",
				"P-1",
                "Q-1",
				"PF-1",
				"Freq-1",
				"S-1",
				"CT-2-1",
				"CT-2-2",
				"CT-2-3",
				"PT-2-1",
				"PT-2-2",
				"PT-2-3",
				"P-2",
				"Q-2",
				"PF-2",
				"Freq-2",
				"S-2",
			};

            for (int i = 0; i < n; i++)
			{
				gird.Rows[i].Cells[0].Value = String.Format("{0}", chName[i]);
				gird.Rows[i].Cells[1].Value = String.Format("{0}", value[i]);
				gird.Rows[i].Cells[2].Value = String.Format("{0}", qual[i]);
				dt = DateTime.FromFileTime(ts[i]);
				gird.Rows[i].Cells[3].Value = String.Format("{0}", dt.ToString());
			}
		}

		public void UpdateCPT(int n, float[] value, byte[] qual, long[] ts)
		{
			if (gridCPT.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updateCPT_Channel(n, value, qual, ts, gridCPT);
				}));
			}
			else
			{
				updateCPT_Channel(n, value, qual, ts, gridCPT);
			}
		}

		private void updateDIO_Channel(int n, byte[] stVal, byte[] qual, long[] ts, DataGridView gird)
		{
			DateTime dt;
			int pntNo;
			for (int i = 0; i < n/2; i++)
			{
				pntNo = i;
				gird.Rows[i].Cells[0].Value = String.Format("Channel-{0}", pntNo + 1);				
				gird.Rows[i].Cells[1].Value = String.Format("{0}", stVal[pntNo]);				
				gird.Rows[i].Cells[2].Value = String.Format("{0}", qual[pntNo]);
				dt = DateTime.FromFileTime(ts[pntNo]);
				gird.Rows[i].Cells[3].Value = String.Format("{0}", dt.ToString());

				if ((int)stVal[pntNo] == 0)
				{
					gird.Rows[i].Cells[0].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[1].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[2].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[3].Style.ForeColor = Color.Black;
				}
				else
				{
					gird.Rows[i].Cells[0].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[1].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[2].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[3].Style.ForeColor = Color.Red;
				}
				
				pntNo = i+20;
				gird.Rows[i].Cells[4].Value = String.Format("Channel-{0}", pntNo + 1);
				gird.Rows[i].Cells[5].Value = String.Format("{0}", stVal[pntNo]);
				gird.Rows[i].Cells[6].Value = String.Format("{0}", qual[pntNo]);
				dt = DateTime.FromFileTime(ts[pntNo]);
				gird.Rows[i].Cells[7].Value = String.Format("{0}", dt.ToString());

				if ((int)stVal[pntNo] == 0)
				{
					gird.Rows[i].Cells[4].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[5].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[6].Style.ForeColor = Color.Black;
					gird.Rows[i].Cells[7].Style.ForeColor = Color.Black;
				}
				else
				{
					gird.Rows[i].Cells[4].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[5].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[6].Style.ForeColor = Color.Red;
					gird.Rows[i].Cells[7].Style.ForeColor = Color.Red;
				}
			}
		}

		public void UpdateDI(int n, byte[] stVal, byte[] qual, long[] ts)
		{
			if (gridCPT.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updateDIO_Channel(n, stVal, qual, ts, gridDI);
				}));
			}
			else
			{
				updateDIO_Channel(n, stVal, qual, ts, gridDI);
			}
		}

		public void UpdateDO(int n, byte[] stVal, byte[] qual, long[] ts)
		{
			if (gridCPT.InvokeRequired)
			{
				this.Invoke(new MethodInvoker(delegate ()
				{
					updateDIO_Channel(n, stVal, qual, ts, gridDO);
				}));
			}
			else
			{
				updateDIO_Channel(n, stVal, qual, ts, gridDO);
			}
		}

		private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
		{

		}

		private void btnMulCtrl1_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrl1();
		}

        private void btnMulCtrl2_Click(object sender, EventArgs e)
        {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrl2();
		}

        private void btnMulCtrl3_Click(object sender, EventArgs e)
        {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrl3();
		}

        private void btnMulCtrl4_Click(object sender, EventArgs e)
        {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrl4();
		}
		private void btnMulCtrlOff_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrlCancel();
			ioserver.multictrl5();
		}
		private void btnMulCtrlCancel_Click(object sender, EventArgs e)
        {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrlCancel();
		}

        private void btnDoTestDB_Click(object sender, EventArgs e)
        {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.testDBDownload();
			testDoType = 0;     // latch type
		}

		private void btnDoTestDB2_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.testDBDownload2();
			testDoType = 1;     // latch, pulse type
		}

		private void btnDoTestDB3_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.testDBDownload3();
			testDoType = 2;     // latch, pulse type
		}

		private void btnDoTestStop_Click(object sender, EventArgs e)
        {
			testDoTimer.Stop();
			testDOPnt = 0;
			testDoFlag = 0;
		}

		private void btnDoTest_Click(object sender, EventArgs e)
		{
			testDoTimer.Start();
			testDOPnt = 0;
			testDOCode = (byte)CTRL_CODE.LATCH_ON;
			testDOMaxPnt = 40;
			testDoFlag = 1;
			//testDoType = 0;		// latch type
		}

		private void btnDo20Test_Click(object sender, EventArgs e)
        {
			testDoTimer.Start();
			testDOPnt = 0;
			testDOCode = (byte)CTRL_CODE.LATCH_ON;
			testDOMaxPnt = 20;
			testDoFlag = 1;
		}

		private void btnDoPulseTest_Click(object sender, EventArgs e)
		{
			testDoTimer.Start();
			testDOPnt = 0;
			testDOCode = (byte)CTRL_CODE.PULSE_ON;
			testDOMaxPnt = 40;
			testDoFlag = 1;
			testDoType = 2;
		}

		private void btnDoAllOff_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrlCancel();
			ioserver.doAllOff();
		}

		private void btnDoAllOn_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.multictrlCancel();
			ioserver.doAllOn();
		}

		private void btnModProbe_Click(object sender, EventArgs e)
		{
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.modProbe();
		}


		//타이머 동작 Function
		public void testDoTick(object sender, EventArgs e)
		{
			int hId = 0;

			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			if (testDoType == 0)
				ioserver.runTestDo(testDOPnt++, testDOCode);
      else if (testDoType == 1) // 혼합타입이면
      {
				if ((testDOPnt % 2) == 0)
                {
					if ((testDoFlag % 2) == 0)
						testDOCode = (byte)CTRL_CODE.LATCH_OFF;
					else
						testDOCode = (byte)CTRL_CODE.LATCH_ON;
				}
				else
					testDOCode = (byte)CTRL_CODE.PULSE_ON;

				ioserver.runTestDo(testDOPnt, testDOCode);
				testDOPnt++;
			}
			else if (testDoType == 2)	// Pulse 타입이면 
      {
				testDOCode = (byte)CTRL_CODE.PULSE_ON;
				ioserver.runTestDo(testDOPnt, testDOCode);
				testDOPnt++;
			}
			else if (testDoType == 3) // 인터벌 제어이면
			{
				int num = int.Parse(boxIntervalCnt.Text);

				if ((testDoFlag % 2) == 0)
					testDOCode = (byte)CTRL_CODE.LATCH_OFF;
				else
				{
					testDOCode = (byte)CTRL_CODE.LATCH_ON;
					testIntervalDoCnt++;
					LogMsg(String.Format("연속제어 : 포인트 {0}, 인터벌 {1}, 카운트 {2}", testDOPnt + 1, int.Parse(boxInterval.Text), testIntervalDoCnt));
				}

				testDoFlag++;
				testDOPnt = comboDoSel.SelectedIndex;
				ioserver.runTestDo(testDOPnt, testDOCode);
				
				if (testIntervalDoCnt > num)
        {
					testDoTimer.Stop();
					testIntervalDoCnt = 0;
					LogMsg(String.Format("연속제어중지 : 포인트 {0}, 인터벌 {1}, 카운트 {2}", testDOPnt + 1, int.Parse(boxInterval.Text), testIntervalDoCnt));
					ioserver.runTestDo(testDOPnt, (byte)CTRL_CODE.LATCH_OFF);
				}
			}

			if ((testDoType == 0) || (testDoType == 1) || (testDoType == 2))
      {
				if (testDOPnt > testDOMaxPnt)
				{
					testDoFlag++;
					testDOPnt = 0;
					if ((testDoFlag % 2) == 0)
						testDOCode = (byte)CTRL_CODE.LATCH_OFF;
					else
						testDOCode = (byte)CTRL_CODE.LATCH_ON;
				}
			}
		}

		private void ReadIniFile()
		{
			var cfg = IOMonitor.IniManager.Load(IniPath);
			netCfg = NetConfig.Load(IniPath);
		}

		// 메뉴 상태 : UDP는 [중지] 없음, TCP는 시작한 동안만 [중지] 활성
		private void UpdateMenuState()
		{
			menuStart.Enabled = !commStarted;
			menuStop.Enabled = commStarted && commTcp;
			string mode = commStarted ? (commTcp ? NetConfig.ModeTcp : NetConfig.ModeUdp) : netCfg.Mode;
			Text = String.Format("IO Monitor [{0}] - {1}", mode, commStarted ? "통신 중" : "정지");
		}

		private string NetConfigText(NetConfig cfg)
		{
			if (!cfg.IsTcp)
				return "통신 방식 UDP";
			return String.Format("통신 방식 TCP, 모듈 {0}", String.Join(", ",
				cfg.Modules.Where(m => m.Use).Select(m => String.Format("{0}({1}ms)", m.Id, m.DumpMs))));
		}

		private void menuSetting_Click(object sender, EventArgs e)
		{
			// 통신 중에는 보기만, 바꾸려면 UDP는 프로그램 재시작, TCP는 [중지] 후 변경
			using (var dlg = new SettingsForm(netCfg, commStarted))
			{
				if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Result == null)
					return;
				netCfg = dlg.Result;
			}
			try
			{
				netCfg.Save(IniPath);
				LogMsg("설정 저장 : " + NetConfigText(netCfg));
			}
			catch (Exception ex)
			{
				LogMsg("설정 저장 실패 : " + ex.Message);
			}
			UpdateMenuState();
		}

		private void menuStart_Click(object sender, EventArgs e)
		{
			if (commStarted)
				return;

			if (netCfg.IsTcp)
			{
				LogMsg("통신 시작 : " + NetConfigText(netCfg) + "  (PC IP 192.168.100.250 필요)");
				tcpServer = new TcpServer(netCfg.Clone(), devinf, this);
				tcpServer.Start();
				commTcp = true;
			}
			else
			{
				StartUdp();
				commTcp = false;
				LogMsg("통신 시작 : " + NetConfigText(netCfg));
			}
			commStarted = true;
			UpdateMenuState();
		}

		private void menuStop_Click(object sender, EventArgs e)
		{
			if (!commStarted || !commTcp || tcpServer == null)
				return;

			// TCP 쓰레드가 LogMsg/Update*에서 Invoke를 쓰므로 UI 쓰레드에서 종료를 기다리면 교착 → 백그라운드에서 중지
			menuStop.Enabled = false;
			menuSetting.Enabled = false;
			LogMsg("TCP 중지 중...");
			TcpServer srv = tcpServer;
			Task.Run(() =>
			{
				srv.Stop(true);
				try
				{
					BeginInvoke(new MethodInvoker(delegate ()
					{
						tcpServer = null;
						commStarted = false;
						commTcp = false;
						menuSetting.Enabled = true;
						UpdateMenuState();
						LogMsg("TCP 중지 완료");
					}));
				}
				catch { }
			});
		}

		private void Form1_FormClosing(object sender, FormClosingEventArgs e)
		{
			// TCP는 [중지]와 같이 연결을 닫는다 (종료 중이므로 쓰레드 종료는 기다리지 않음)
			if (tcpServer != null)
				tcpServer.Stop(false);
		}

		// 기존 UDP 통신 쓰레드 시작 (기존 생성자에서 하던 그대로)
		private void StartUdp()
		{
			unsol_thread = new Thread(new ParameterizedThreadStart(UnsolServerHandle));
			unsol_thread.IsBackground = true;
			unsol_thread.Start(0);

			iom_thread = new Thread(new ParameterizedThreadStart(IOserverHandle));
			iom_thread.IsBackground = true;
			iom_thread.Start(0);
		}

    private void comboDoSel_SelectedIndexChanged(object sender, EventArgs e)
    {
			int hId = 0;

			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.setSelDoPnt(comboDoSel.SelectedIndex);
		}

    private void boxInterval_TextChanged(object sender, EventArgs e)
    {
			int hId = 0;
			int num = int.Parse(boxInterval.Text);

			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.setInterval(num*1000);
			if (testDoTimer != null)
      {
				testDoTimer.Interval = num * 1000;
      }
		}

    private void boxIntervalCnt_TextChanged(object sender, EventArgs e)
    {
			int hId = 0;
			int num = int.Parse(boxIntervalCnt.Text);

			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.setIntervalCnt(num);
		}

    private void btnDoOn_Click(object sender, EventArgs e)
    {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.runTestDo(comboDoSel.SelectedIndex, (byte)CTRL_CODE.LATCH_ON);
		}

    private void btnDoOff_Click(object sender, EventArgs e)
    {
			int hId = 0;
			IOserver ioserver = new IOserver(hId, cl, devlist, devinf, remoteport, this);
			ioserver.runTestDo(comboDoSel.SelectedIndex, (byte)CTRL_CODE.LATCH_OFF);
		}

    private void btnIntervalCtrlStart_Click(object sender, EventArgs e)
    {
			testDoTimer.Start();
			testDOPnt = comboDoSel.SelectedIndex;
			testDOCode = (byte)CTRL_CODE.LATCH_ON;
			testDoFlag = 1;
			testDoType = 3;
			LogMsg(String.Format("연속제어 시작 : 포인트 {0}, 인터벌 {1}, 카운트 {2}", testDOPnt+1, int.Parse(boxInterval.Text), int.Parse(boxIntervalCnt.Text)));
		}

    private void btnIntervalCtrlStop_Click(object sender, EventArgs e)
    {
			testDoTimer.Stop();
			testDOPnt = comboDoSel.SelectedIndex;
			testDoFlag = 0;
			testIntervalDoCnt = 0;
			LogMsg(String.Format("연속제어 중지 : 포인트 {0}, 인터벌 {1}, 카운트 {2}", testDOPnt + 1, int.Parse(boxInterval.Text), int.Parse(boxIntervalCnt.Text)));
		}

    public Form1()
		{
			InitializeComponent();
			for (int i = 0; i < 20; i++)
				gridDI.Rows.Add();
			for (int i = 0; i < 20; i++)
				gridDO.Rows.Add();
			for (int i = 0; i < 8; i++)
				gridAI.Rows.Add();
			for (int i = 0; i < 12; i++)
				gridCT.Rows.Add();
			for (int i = 0; i < 16; i++)
				gridPT.Rows.Add();
			for (int i = 0; i < 22; i++)
				gridCPT.Rows.Add();

			ReadIniFile();

			devinf = new DeviceInf[20];
			for (int i = 0; i < devinf.Length; i++)
			{
				DeviceSetting dset = new DeviceSetting(i);
				devinf[i] = new DeviceInf(i, dset.addr, dset.eth0, dset.eth1, remoteport, 0, i);
				devinf[i].set = dset;
				Console.WriteLine(String.Format("IOM addr={0}, mtype={1}", devinf[i].addr, (IO_MOD_TYPE_ENUM)devinf[i].mtype));
			}

			// 통신은 [시작] 메뉴에서 시작한다 (StartUdp)

			testDoTimer.Interval = 5000;
			testDoTimer.Tick += new EventHandler(testDoTick);

			FormClosing += Form1_FormClosing;
			UpdateMenuState();
			LogMsg("설정 : " + NetConfigText(netCfg) + "  ([시작]을 누르면 통신 시작)");
		}
	}
}

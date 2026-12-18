//using System;
//using System.Collections.Generic;
//using System.ComponentModel;
//using System.Data;
//using System.Drawing;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
////using System.Windows.Forms;
//using System.Xml;
//using Lid.ModulePointSetting;

//namespace Lid
//{
//	namespace Parsing
//	{
		//public static string dirroute = System.Environment.CurrentDirectory;

		//public class Parsing
		//{
		//	public List<Dictionary<string, string>> _dataPointList = new List<Dictionary<string, string>>();
		//	public List<Dictionary<string, string>> _mapPointList = new List<Dictionary<string, string>>();

		//	public ModuleGroupList moduleinfoload(string path)
		//	{
		//		ModuleGroupList _mgList = new ModuleGroupList();
		//		_mgList.mglist.Clear();
		//		XmlDocument xmlDoc = new XmlDocument();
		//		//xmlDoc.Load(dirroute + "/IED1_setting.xml"); //xml파일경로,이름입력
		//		xmlDoc.Load(path); //xml파일경로,이름입력

		//		XmlNode ModulesetTreev = xmlDoc.SelectSingleNode("/PointMap/ModulesetTreeview");
		//		XmlNode deviceMappingList = xmlDoc.SelectSingleNode("/PointMap/MappingsetTreeview");


		//		XmlNodeList mappointList = deviceMappingList.ChildNodes;
		//		foreach (XmlNode childNode in mappointList)
		//		{
		//			Dictionary<string, string> pointDict = new Dictionary<string, string>();
		//			pointDict["DeviceName"] = childNode.Attributes["DeviceName"].Value;
		//			pointDict["Reference"] = childNode.Attributes["Reference"].Value;
		//			pointDict["ModulePoint"] = childNode.Attributes["ModulePoint"].Value;

		//			_mapPointList.Add(pointDict);
		//		}
		//		foreach (XmlNode node in ModulesetTreev)
		//		{
		//			MG mg = new MG(node.Attributes["text"].Value);
		//			_mgList.mglist.Add(mg);
		//			if (node.HasChildNodes)
		//			{
		//				foreach (XmlNode childnode in node)  //db 에서 모듈정보가져오기
		//				{
		//					//MD md = new MD(childnode.Attributes["text"].Value, childnode.Attributes["type"].Value, childnode.Attributes["gname"].Value, childnode.Attributes["mdid"].Value, int.Parse(childnode.Attributes["id"].Value), int.Parse(childnode.Attributes["modulepointcount"].Value), childnode.Attributes["ip"].Value, childnode.Attributes["description"].Value, childnode.Attributes["inputpower"].Value, childnode.Attributes["inputrate"].Value, childnode.Attributes["commmethod"].Value, childnode.Attributes["commcycle"].Value);
		//					int modpointcount = 0;
		//					try
		//					{
		//						modpointcount = int.Parse(childnode.Attributes["modulepointcount"].Value);
		//					}
		//					catch (Exception)
		//					{
		//						modpointcount = 0;
		//					}

		//					int phypointcount = 0;
		//					try
		//					{
		//						phypointcount = int.Parse(childnode.Attributes["phypointcount"].Value);
		//					}
		//					catch (Exception)
		//					{
		//						phypointcount = modpointcount;
		//					}

		//					MD md = new MD(childnode.Attributes["text"].Value,
		//									childnode.Attributes["type"].Value,
		//									childnode.Attributes["gname"].Value,
		//									int.Parse(childnode.Attributes["id"].Value),
		//									int.Parse(childnode.Attributes["modulepointcount"].Value),
		//									phypointcount,
		//									childnode.Attributes["description"].Value);

		//					mg.mdlist.Add(md);

		//					if (childnode.HasChildNodes)
		//					{
		//						for (int i = 0; i < childnode.ChildNodes.Count; i++) //db 에서 포인트정보가져오기
		//						{

		//							POINT mp = new POINT(childnode.Attributes["type"].Value, childnode, i);
		//							md.list.Add(mp);

		//						}

		//					}
		//					md.addpointmapping(_dataPointList, _mapPointList);  //61850 맵핑정보 가져오기
		//				}
		//			}
		//			//i++;

		//		}
		//		return _mgList;
		//	}
		//}

		//public class ModuleGroupList
		//{
		//	public List<MG> mglist = new List<MG>();
		//	public void setMGListVal()
		//	{
		//		int mglistCount = this.mglist.Count;
		//		for (int ix = 0; ix < mglistCount; ix++)
		//		{
		//			List<MD> mdl = this.mglist[ix].mdlist;

		//		}
		//	}

		//}

		//public class MG
		//{
		//	public string groupname;
		//	public List<MD> mdlist = new List<MD>();

		//	public MG(string groupname)
		//	{
		//		this.groupname = groupname;
		//	}
		//}

		//public class MD
		//{
		//	public int id;   // 1~20 //통신주소
		//	public int pointcount;    //DI 40개 DO 40개 AI 8개 CT 12개 PT 16개 CTPT24개 INTERLOCK 20
		//	public int phypointcount; // DO module 물리 포인트 
		//							  //public int cycle; //통신주기 
		//	public string name;    // ex) DI-1,DO-2,AI-3,CT-4,PT-5,CTPT-6 
		//	public string typename;   // DI,DO,CT,AI,PT,CTPT,DO_C,DO_I,DO_H 
		//	public string gname; // DIModule,DOModule,AIModule
		//						 //public string mdid; // ex) DI-1,DO-1,AI-1
		//						 //public string ip; // ipaddress
		//	public string description = ""; // description
		//									//public string inputpower =""; // inputpower
		//									//public string inputrate= ""; // inputrate
		//									//public string commmethod = "Ethernet"; // commmethod
		//									//public string commcycle = ""; // commcycle



		//	public List<POINT> list = new List<POINT>();

		//	public MD(string name, string typename, string gname, int id, int pointcount) // 최초 모듈 추가
		//	{
		//		this.id = id;  //통신주소
		//		this.gname = gname;
		//		this.name = name;  //이름(타입+숫자)
		//		this.typename = typename;
		//		//this.mdid = mdid; //모듈 아이디 
		//		this.pointcount = pointcount;
		//		//this.cycle = cycle;
		//		//this.ip = ip;
		//		//for (int ix = 0; ix < distate.Length; ix++)
		//		//    distate[ix] = 1;   //임시처리
		//		//for (int ix = 0; ix < debounceTime.Length; ix++)
		//		//    debounceTime[ix] = 0;   //임시처리
		//	}

		//	public MD(string name, string typename, string gname, int id, int pointcount, int phypointcount, string description) // DB에서 불러와서 모듈 추가
		//	{
		//		this.name = name;
		//		this.typename = typename;
		//		this.gname = gname;
		//		this.id = id;
		//		this.pointcount = pointcount;
		//		this.description = description;
		//		this.phypointcount = phypointcount;
		//	}

		//	public string getLDevice(string reference)
		//	{
		//		string[] referenceSplitList = reference.Split('/');
		//		return referenceSplitList[0];

		//	}
		//	public void addpointmapping(List<Dictionary<string, string>> _PointList, List<Dictionary<string, string>> _mapPointList)
		//	{
		//		////맵핑이전 초기화
		//		//for (int i = 0; i < this.pointcount; i++)
		//		//{
		//		//    this.list[i].mapPoint = "";
		//		//    this.list[i].pointGroup = "";
		//		//    this.list[i].LDevice = "";
		//		//    this.list[i].Reference = "";
		//		//    this.list[i].name = "";
		//		//}


		//		for (int i = 0; i < this.pointcount; i++)
		//		{
		//			for (int j = 0; j < _mapPointList.Count; j++)
		//			{
		//				if (this.list[i].modulepoint == _mapPointList[j]["ModulePoint"])
		//				{
		//					this.list[i].Reference = _mapPointList[j]["Reference"];
		//					this.list[i].name = _mapPointList[j]["DeviceName"];
		//				}
		//			}
		//		}
		//		for (int i = 0; i < this.pointcount; i++)
		//		{
		//			for (int j = 0; j < _PointList.Count; j++)
		//			{
		//				if (this.list[i].Reference == _PointList[j]["Reference"])
		//				{
		//					this.list[i].mapPoint = _PointList[j]["mapPoint"];
		//					this.list[i].pointGroup = _PointList[j]["deviceType"];
		//					this.list[i].LDevice = getLDevice(_PointList[j]["Reference"]); //CTRL, PROT, MEAS , ALRM

		//				}
		//			}
		//		}
		//	}
		//}

//		public class POINT
//		{
//			// 전체타입 공통 속성
//			public int status;
//			public string modulepoint = "";
//			public string Use = "1";
//			//public string PointLOC = "";
//			//public string AddData = "";
//			public string Reference = "";
//			public string mapPoint = "";
//			public string pointGroup = "";
//			public string LDevice = "";
//			public string name = "";
//			public string type = "";

//			// DI 속성
//			public string debounce = "16";
//			//public int dBounceTime= 0; //관련코드 삭제할것
//			public string statustext = "열림/닫힘";
//			public string offlinedefault = "0";
//			//off;inedefault 추가 디폴트값 0 

//			// DO_C 속성
//			//public string controlstatus = "";
//			public string holdtime = "500";//holdtime으로 변경할것

//			// DO_I 속성


//			// DO_H 속성
//			public string subtype = "single";
//			public string phy0 = "";
//			public string phy1 = "";

//			// AI,CT,PT,CTPT 공통속성

//			public string scale = "1.000000";
//			public string offset = "0.000000";
//			public string scope = "mA";

//			//AI 속성
//			public string signalkind = "0~1mA";

//			//CT,PT,CTPT 속성
//			public string signalstand = "0~5A(CT)";

//			public POINT(string modulepoint, string type)  //add module 시 최초 생성 point  
//			{
//				this.modulepoint = modulepoint; //ex)DI-1-1
//				this.type = type;

//			}

//			public POINT(string type, XmlNode childnode, int i)  //DB에서 불러오는 포인트 
//			{
//				if (type == "DI")
//				{
//					this.debounce = childnode.ChildNodes[i].Attributes["debounce"].Value;
//					this.statustext = childnode.ChildNodes[i].Attributes["statustext"].Value;
//					this.offlinedefault = childnode.ChildNodes[i].Attributes["offlinedefault"].Value;
//#if false
//					try
//					{
//						this.subtype = childnode.ChildNodes[i].Attributes["subtype"].Value;
//					}
//					catch (Exception)
//					{
//						this.subtype = "single";
//					}
//					try
//					{
//						this.phy0 = childnode.ChildNodes[i].Attributes["phy0"].Value;
//					}
//					catch (Exception)
//					{
//						this.phy0 = "0";
//					}
//					try
//					{
//						this.phy1 = childnode.ChildNodes[i].Attributes["phy1"].Value;
//					}
//					catch (Exception)
//					{
//						this.phy1 = "0";
//					}
//#endif
//				}
//				else if (type == "DO_C")
//				{
//					this.holdtime = childnode.ChildNodes[i].Attributes["holdtime"].Value; //holdtime 
//				}
//				else if (type == "DO_I")
//				{

//				}
//				else if (type == "DO_H")
//				{
//					this.subtype = childnode.ChildNodes[i].Attributes["subtype"].Value;
//					this.holdtime = childnode.ChildNodes[i].Attributes["holdtime"].Value; //holdtime 
//					this.phy0 = childnode.ChildNodes[i].Attributes["phy0"].Value;
//					this.phy1 = childnode.ChildNodes[i].Attributes["phy1"].Value;
//				}
//				else if (type == "AI")
//				{
//					this.scale = childnode.ChildNodes[i].Attributes["scale"].Value;
//					this.offset = childnode.ChildNodes[i].Attributes["offset"].Value;
//					this.scope = childnode.ChildNodes[i].Attributes["scope"].Value; // unit
//					this.signalkind = childnode.ChildNodes[i].Attributes["signalkind"].Value;
//				}
//				else if (type == "CT" || type == "PT" || type == "CTPT")
//				{

//					this.scale = childnode.ChildNodes[i].Attributes["scale"].Value;
//					this.offset = childnode.ChildNodes[i].Attributes["offset"].Value;
//					this.scope = childnode.ChildNodes[i].Attributes["scope"].Value;
//					this.signalstand = childnode.ChildNodes[i].Attributes["signalstand"].Value;

//				}

//				this.modulepoint = childnode.ChildNodes[i].Attributes["modulepoint"].Value; //ex)DI-1-1
//				this.Use = childnode.ChildNodes[i].Attributes["Use"].Value;
//				this.type = childnode.ChildNodes[i].Attributes["type"].Value;
//			}
//		}
//	}
//}
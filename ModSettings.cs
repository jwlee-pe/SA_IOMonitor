using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IOMonitor
{
  public class IniDiConfig
  {
    public Dictionary<string, int> Debounce { get; set; } = new Dictionary<string, int>();
    public int[] DebounceArray { get; private set; }

    public IniDiConfig()
    {
      DebounceArray = new int[40]; // 기본 40채널
    }

    public void BuildArrayFromDict()
    {
      for (int i = 0; i < DebounceArray.Length; i++)
      {
        string key = string.Format("debounce{0:D2}", i + 1);
        int val;
        if (Debounce.TryGetValue(key, out val))
          DebounceArray[i] = val;
        else
          DebounceArray[i] = 0;
      }
    }
  }

  public class IniDoConfig
  {
    public string DoType { get; set; } = "PULSE";
    public Dictionary<string, int> HoldTime { get; set; } = new Dictionary<string, int>();
    public int[] HoldTimeArray { get; private set; }

    public IniDoConfig()
    {
      HoldTimeArray = new int[40];
    }

    public void BuildArrayFromDict()
    {
      for (int i = 0; i < HoldTimeArray.Length; i++)
      {
        string key = string.Format("holdtime{0:D2}", i + 1);
        int val;
        if (HoldTime.TryGetValue(key, out val))
          HoldTimeArray[i] = val;
        else
          HoldTimeArray[i] = 0;
      }
    }
  }

  public class IniAiPoint
  {
    public string Type { get; set; } = "1K";
    public double Scale { get; set; } = 1;
    public double Offset { get; set; } = 0;
  }

  public class IniAiConfig
  {
    public Dictionary<int, IniAiPoint> Points { get; set; } = new Dictionary<int, IniAiPoint>();

    // 인덱스 접근용 배열
    public int[] TypeArray { get; private set; }
    public double[] ScaleArray { get; private set; }
    public double[] OffsetArray { get; private set; }

    public IniAiConfig()
    {
      // 기본 8채널
      TypeArray = new int[8];
      ScaleArray = new double[8];
      OffsetArray = new double[8];

      // 디폴트 채워두기
      for (int i = 0; i < 8; i++)
      {
        TypeArray[i] = 1;   // 1K
        ScaleArray[i] = 1.0;
        OffsetArray[i] = 0.0;
      }
    }

    public void BuildArrayFromDict()
    {
      // 1~8 채널로 가정
      for (int i = 0; i < 8; i++)
      {
        int idx = i + 1;

        IniAiPoint p;
        if (Points.TryGetValue(idx, out p))
        {
          TypeArray[i] = MapTypeToCode(p.Type);
          ScaleArray[i] = p.Scale;
          OffsetArray[i] = p.Offset;
        }
        else
        {
          // INI에 없으면 디폴트
          TypeArray[i] = 1;     // 1K
          ScaleArray[i] = 1.0;
          OffsetArray[i] = 0.0;
        }
      }
    }

    private int MapTypeToCode(string type)
    {
      if (string.IsNullOrEmpty(type))
        return 0;

      type = type.Trim().ToUpper();

      if (type == "1K") return 1;
      if (type == "10K") return 2;
      if (type == "PT100") return 3;
      if (type == "1MA") return 4;
      if (type == "20MA") return 5;
      if (type == "5V") return 6;

      return 0;
    }
  }

  public class IniIoConfig
  {
    public IniDiConfig DI { get; set; } = new IniDiConfig();
    public IniDoConfig DO { get; set; } = new IniDoConfig();
    public IniAiConfig AI { get; set; } = new IniAiConfig();
  }

  // [NET] 섹션 : 통신 방식과 TCP 접속 모듈 목록
  //   mode=UDP|TCP
  //   modules=모듈ID:덤프주기(ms):사용(1/0),...   (예: 16:1000:1,1:500:1)
  public class NetModule
  {
    public const int MinId = 1, MaxId = 19;
    // 덤프 요청이 연결 유지 역할도 함 : 모듈은 60초 무수신이면 연결을 끊으므로 최대 30초
    public const int MinDumpMs = 100, MaxDumpMs = 30000, DefaultDumpMs = 1000;

    public int Id { get; set; } = 16;
    public int DumpMs { get; set; } = DefaultDumpMs;
    public bool Use { get; set; } = true;

    public NetModule Clone()
    {
      return new NetModule { Id = Id, DumpMs = DumpMs, Use = Use };
    }
  }

  public class NetConfig
  {
    public const string ModeUdp = "UDP", ModeTcp = "TCP";

    public string Mode { get; set; } = ModeUdp;
    public List<NetModule> Modules { get; set; } = new List<NetModule>();

    public bool IsTcp { get { return Mode == ModeTcp; } }

    public NetConfig Clone()
    {
      var c = new NetConfig { Mode = Mode };
      foreach (var m in Modules)
        c.Modules.Add(m.Clone());
      return c;
    }

    public string ModulesToString()
    {
      return string.Join(",", Modules.Select(m => string.Format("{0}:{1}:{2}", m.Id, m.DumpMs, m.Use ? 1 : 0)));
    }

    public static NetConfig Load(string path)
    {
      var cfg = new NetConfig();
      string section = "";

      if (File.Exists(path))
      {
        foreach (var raw in File.ReadAllLines(path))
        {
          var line = raw.Trim();
          if (string.IsNullOrEmpty(line) || line.StartsWith(";") || line.StartsWith("#")) continue;
          if (line.StartsWith("[") && line.EndsWith("]"))
          {
            section = line.Substring(1, line.Length - 2).Trim().ToUpper();
            continue;
          }
          if (section != "NET") continue;

          int eq = line.IndexOf('=');
          if (eq < 0) continue;
          var key = line.Substring(0, eq).Trim();
          var val = StripComment(line.Substring(eq + 1));

          if (key.Equals("mode", StringComparison.OrdinalIgnoreCase))
            cfg.Mode = val.Equals(ModeTcp, StringComparison.OrdinalIgnoreCase) ? ModeTcp : ModeUdp;
          else if (key.Equals("modules", StringComparison.OrdinalIgnoreCase))
            ParseModules(cfg.Modules, val);
        }
      }

      if (cfg.Modules.Count == 0)
        cfg.Modules.Add(new NetModule());   // 기본 16번, 1000ms, 사용
      return cfg;
    }

    // [NET] 섹션만 새로 쓰고 다른 섹션([DI] [DO] [AI] 등)은 그대로 둔다
    public void Save(string path)
    {
      var outLines = new List<string>();
      bool inNet = false;

      if (File.Exists(path))
      {
        foreach (var raw in File.ReadAllLines(path))
        {
          var line = raw.Trim();
          if (line.StartsWith("[") && line.EndsWith("]"))
          {
            inNet = line.Substring(1, line.Length - 2).Trim().ToUpper() == "NET";
            if (inNet) continue;
          }
          if (!inNet)
            outLines.Add(raw);
        }
      }

      while (outLines.Count > 0 && string.IsNullOrWhiteSpace(outLines[outLines.Count - 1]))
        outLines.RemoveAt(outLines.Count - 1);
      if (outLines.Count > 0)
        outLines.Add("");

      outLines.Add("[NET]");
      outLines.Add("mode=" + Mode);
      outLines.Add("modules=" + ModulesToString());

      File.WriteAllLines(path, outLines);
    }

    private static string StripComment(string s)
    {
      int sc = s.IndexOf(';');
      if (sc >= 0) s = s.Substring(0, sc);
      return s.Trim();
    }

    private static void ParseModules(List<NetModule> list, string val)
    {
      foreach (var item in val.Split(','))
      {
        var f = item.Split(':');
        int id, ms = NetModule.DefaultDumpMs, use = 1;
        if (f.Length < 1 || !int.TryParse(f[0].Trim(), out id)) continue;
        if (id < NetModule.MinId || id > NetModule.MaxId) continue;
        if (list.Any(m => m.Id == id)) continue;    // 중복 ID 무시
        if (f.Length > 1 && !int.TryParse(f[1].Trim(), out ms)) ms = NetModule.DefaultDumpMs;
        if (f.Length > 2 && !int.TryParse(f[2].Trim(), out use)) use = 1;
        ms = Math.Max(NetModule.MinDumpMs, Math.Min(NetModule.MaxDumpMs, ms));
        list.Add(new NetModule { Id = id, DumpMs = ms, Use = use != 0 });
      }
    }
  }

  public class IniManager
  {
    private static readonly string DefaultIniText = @"
[DI]
debounce01=16
debounce02=16
debounce03=16
debounce04=16
debounce05=16
debounce06=16
debounce07=16
debounce08=16
debounce09=16
debounce10=16
debounce11=16
debounce12=16
debounce13=16
debounce14=16
debounce15=16
debounce16=16
debounce17=16
debounce18=16
debounce19=16
debounce20=16
debounce21=16
debounce22=16
debounce23=16
debounce24=16
debounce25=16
debounce26=16
debounce27=16
debounce28=16
debounce29=16
debounce30=16
debounce31=16
debounce32=16
debounce33=16
debounce34=16
debounce35=16
debounce36=16
debounce37=16
debounce38=16
debounce39=16
debounce40=16

[DO]
doType=PULSE
holdtime01=1000
holdtime02=1000
holdtime03=1000
holdtime04=1000
holdtime05=1000
holdtime06=1000
holdtime07=1000
holdtime08=1000
holdtime09=1000
holdtime10=1000
holdtime11=1000
holdtime12=1000
holdtime13=1000
holdtime14=1000
holdtime15=1000
holdtime16=1000
holdtime17=1000
holdtime18=1000
holdtime19=1000
holdtime20=1000
holdtime21=1000
holdtime22=1000
holdtime23=1000
holdtime24=1000
holdtime25=1000
holdtime26=1000
holdtime27=1000
holdtime28=1000
holdtime29=1000
holdtime30=1000
holdtime31=1000
holdtime32=1000
holdtime33=1000
holdtime34=1000
holdtime35=1000
holdtime36=1000
holdtime37=1000
holdtime38=1000
holdtime39=1000
holdtime40=1000

[AI]
PNT1_TYPE=1K
PNT1_SCALE=1
PNT1_OFFSET=0
PNT2_TYPE=1K
PNT2_SCALE=1
PNT2_OFFSET=0
PNT3_TYPE=1K
PNT3_SCALE=1
PNT3_OFFSET=0
PNT4_TYPE=1K
PNT4_SCALE=1
PNT4_OFFSET=0
PNT5_TYPE=1K
PNT5_SCALE=1
PNT5_OFFSET=0
PNT6_TYPE=1K
PNT6_SCALE=1
PNT6_OFFSET=0
PNT7_TYPE=1K
PNT7_SCALE=1
PNT7_OFFSET=0
PNT8_TYPE=1K
PNT8_SCALE=1
PNT8_OFFSET=0
".Trim();

    public static IniIoConfig Load(string path)
    {
      if (!File.Exists(path))
      {
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        File.WriteAllText(path, DefaultIniText);
      }

      var cfg = new IniIoConfig();
      string currentSection = "";

      foreach (var raw in File.ReadAllLines(path))
      {
        var line = raw.Trim();
        if (string.IsNullOrEmpty(line)) continue;
        if (line.StartsWith(";") || line.StartsWith("#")) continue;

        if (line.StartsWith("[") && line.EndsWith("]"))
        {
          currentSection = line.Substring(1, line.Length - 2).ToUpper();
          continue;
        }

        int eq = line.IndexOf('=');
        if (eq < 0) continue;

        var key = line.Substring(0, eq).Trim();
        var val = line.Substring(eq + 1).Trim();

        switch (currentSection)
        {
          case "DI":
            int dval;
            if (key.StartsWith("debounce", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(val, out dval))
              cfg.DI.Debounce[key] = dval;
            break;

          case "DO":
            if (key.Equals("doType", StringComparison.OrdinalIgnoreCase))
              cfg.DO.DoType = val;
            else
            {
              int hval;
              if (key.StartsWith("holdtime", StringComparison.OrdinalIgnoreCase) &&
                  int.TryParse(val, out hval))
                cfg.DO.HoldTime[key] = hval;
            }
            break;

          case "AI":
            ParseAi(cfg.AI, key, val);
            break;
        }
      }

      // 누락된 AI 보정
      for (int i = 1; i <= 8; i++)
      {
        if (!cfg.AI.Points.ContainsKey(i))
          cfg.AI.Points[i] = new IniAiPoint();
      }

      // 배열 변환
      cfg.DI.BuildArrayFromDict();
      cfg.DO.BuildArrayFromDict();
      cfg.AI.BuildArrayFromDict();

      return cfg;
    }

    private static void ParseAi(IniAiConfig ai, string key, string value)
    {
      if (!key.StartsWith("PNT", StringComparison.OrdinalIgnoreCase)) return;
      int underscore = key.IndexOf('_');
      if (underscore < 0) return;

      int idx;
      if (!int.TryParse(key.Substring(3, underscore - 3), out idx)) return;

      IniAiPoint point;
      if (!ai.Points.TryGetValue(idx, out point))
      {
        point = new IniAiPoint();
        ai.Points[idx] = point;
      }

      string field = key.Substring(underscore + 1).ToUpper();
      switch (field)
      {
        case "TYPE":
          point.Type = value;
          break;
        case "SCALE":
          double s;
          if (double.TryParse(value, out s)) point.Scale = s;
          break;
        case "OFFSET":
          double o;
          if (double.TryParse(value, out o)) point.Offset = o;
          break;
      }
    }
  }
}
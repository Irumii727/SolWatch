using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace SolWatch {
    public sealed class Signal {
        public string Name;
        public DateTime At;
        public override string ToString() {return Name+"  "+At.ToLocalTime().ToString("MMM d, yyyy h:mm:ss tt");}
        public Signal(string name, DateTime when) { Name = name; At = when; }
    }

    public sealed class Radar {
        public static readonly string[] Targets = { "NULL", "GLITCHED", "DREAMSPACE", "CYBERSPACE", "SINGULARITY", "THE RADIANT FOREST" };
        public static readonly string[] Concerts={"SHOW","ODO","VIVARIUM","MONSTRUO","USSEEWA"};
        public static bool Concert(string name){return Array.IndexOf(Concerts,name)>=0;}
        public static readonly int[] Seconds = { 99, 164, 192, 720, 1200, 900 };
        static readonly string[] Regular = { "NORMAL", "WINDY", "SNOWY", "RAINY", "SAND STORM", "HELL", "STARFALL", "HEAVEN", "LOST FOREST", "CORRUPTION" };
        public readonly List<Signal> Timeline = new List<Signal>();
        public int HistoryVersion { get; private set; }
        public const int HistoryLimit=1000;
        public static bool Rare(string name) {return Array.IndexOf(Targets,name)>=0;}
        public IEnumerable<Signal> Filter(int mode) {
            return Timeline.Where(s=>mode==2 || (mode==3 ? Concert(s.Name) : mode==1 ? Rare(s.Name) : s.Name!="NORMAL"));
        }
        // Only the time and recognized biome are retained. Importing old entries never arms an alert.
        public void Restore(string file) {
            if(!File.Exists(file))return;
            foreach(var line in File.ReadLines(file).Take(HistoryLimit).Reverse()){
                var fields=line.Split('\t'); DateTime utc;
                if(fields.Length!=2 || !(Rare(fields[1])||Concert(fields[1])||Regular.Contains(fields[1])))continue;
                if(DateTime.TryParseExact(fields[0],"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out utc)
                    && utc.Kind==DateTimeKind.Utc && utc<=DateTime.UtcNow.AddSeconds(5)) Record(new Signal(fields[1],utc));
            }
        }
        public void SaveHistory(string file) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+".new";
            File.WriteAllLines(temp,Timeline.Select(s=>s.At.ToString("o",CultureInfo.InvariantCulture)+"\t"+s.Name));
            if(File.Exists(file))File.Replace(temp,file,null);
            else File.Move(temp,file);
        }
        void Record(Signal entry) {
            // The previous run's cache may overlap recent Player files. Keep the first report of a run.
            if(Timeline.Count>=HistoryLimit && entry.At<Timeline[HistoryLimit-1].At)return;
            int pos=Timeline.FindIndex(s=>s.At<=entry.At);
            if(pos<0)pos=Timeline.Count;
            if(pos<Timeline.Count && Timeline[pos].Name==entry.Name)return;
            if(pos>0 && Timeline[pos-1].Name==entry.Name)Timeline[pos-1]=entry;
            else {
                if(pos>=HistoryLimit)return;
                Timeline.Insert(pos,entry);
                if(Timeline.Count>HistoryLimit)Timeline.RemoveAt(HistoryLimit);
            }
            HistoryVersion++;
        }
        public readonly List<Signal> Recent = new List<Signal>();
        public Signal Current;
        public DateTime LastReport = DateTime.MinValue;
        public int Transitions, RareTransitions, Reports;
        public bool[] Enabled = Enumerable.Repeat(true, Targets.Length).ToArray();
        public string DirectoryPath;
        public string Warning = "";
        public DateTime LastCheck;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength=32768, RecursionLimit=12 };
        readonly Dictionary<string,Cursor> cursors = new Dictionary<string,Cursor>(StringComparer.OrdinalIgnoreCase);
        DateTime nextScan = DateTime.MinValue;
        bool fired;

        public Radar(string folder) { DirectoryPath = folder; }
        public static string DefaultFolder() {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","Local","Roblox","logs");
            if (Directory.Exists(path)) return path;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Roblox","logs");
        }
        public sealed class Envelope { public string command {get;set;} public Detail data {get;set;} }
        public sealed class Detail { public ImageTag smallImage {get;set;} public ImageTag largeImage {get;set;} }
        public sealed class ImageTag { public string hoverText {get;set;} }

        // Only Sol's RNG's published large-image label is a biome. Ignore chat, auras and null JSON values.
        public Signal Parse(string line) {
            const string tag = "[BloxstrapRPC]";
            if (line.Length < 52 || line.Length > 32768) return null;
            int at = line.IndexOf(tag, StringComparison.Ordinal);
            if (at < 0 || !line.Substring(0,at).Contains("[FLog::CreatorOutput]")) return null;
            DateTime t;
            int comma = line.IndexOf(',');
            if (comma<1 || comma>35 || !DateTime.TryParse(line.Substring(0,comma),CultureInfo.InvariantCulture,
                  DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out t)) return null;
            try {
                var e = json.Deserialize<Envelope>(line.Substring(at+tag.Length).Trim());
                if(e==null || e.command!="SetRichPresence" || e.data==null || e.data.smallImage==null ||
                   e.data.smallImage.hoverText!="Sol's RNG" || e.data.largeImage==null || e.data.largeImage.hoverText==null) return null;
                string b=e.data.largeImage.hoverText.Trim().ToUpperInvariant().Replace('_',' ');
                switch(b) {
                    case "\u5531": b="SHOW";break;
                    case "\u8E0A": b="ODO";break;
                    case "\u30D3\u30D0\u30EA\u30A6\u30E0": b="VIVARIUM";break;
                    case "\u30E2\u30F3\u30B9\u30C8\u30ED": b="MONSTRUO";break;
                    case "\u3046\u3063\u305B\u3047\u308F": case "USSEWA": b="USSEEWA";break;
                    case "GLITCH": b="GLITCHED"; break;
                    case "RADIANT FOREST": b="THE RADIANT FOREST"; break;
                    case "DREAM SPACE": b="DREAMSPACE"; break;
                    case "CYBER SPACE": b="CYBERSPACE"; break;
                    case "SANDSTORM": b="SAND STORM"; break;
                }
                if(!Targets.Contains(b) && !Concert(b) && !Regular.Contains(b)) return null;
                return new Signal(b,t);
            } catch (Exception) { return null; }
        }
        public void Accept(Signal s) {
            if(s==null || s.At<LastReport) return;
            LastReport=s.At; Reports++;
            if(Current!=null && Current.Name==s.Name) return;
            Current=s; Transitions++; fired=false;
            Record(s);
            if(Array.IndexOf(Targets,s.Name)<0) return;
            RareTransitions++;
            Recent.Insert(0,s);
            if(Recent.Count>6) Recent.RemoveAt(6);
        }
        public int Remaining(DateTime now) {
            if(Current==null) return 0;
            int i=Array.IndexOf(Targets,Current.Name);
            if(i<0) return 0;
            return Math.Max(0, Math.Min(Seconds[i], (int)Math.Ceiling((Current.At.AddSeconds(Seconds[i])-now).TotalSeconds)));
        }
        readonly DateTime[] lastAlertAt = new DateTime[Targets.Length];
        public Signal TakeAlert(DateTime now) {
            if(fired || Remaining(now)==0 || Current.At>now.AddSeconds(2)) return null;
            fired=true;
            int i=Array.IndexOf(Targets,Current.Name);
            if(!Enabled[i]) return null;
            // Suppress repeat alerts for this biome without changing detection or history.
            if(lastAlertAt[i]!=DateTime.MinValue && now>=lastAlertAt[i] && (now-lastAlertAt[i]).TotalSeconds<60) return null;
            lastAlertAt[i]=now;
            return Current;
        }

        // Tail bounded portions of recent Player logs. A new Player file is discovered after a rejoin.
        sealed class Cursor { public long Offset=-1; public byte[] Tail=new byte[0]; public DateTime Creation; }
        void ReadNew(string file,Cursor c,List<Signal> items) {
            using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,8192,FileOptions.SequentialScan)) {
                long size=stream.Length;
                if(c.Offset==size) return;
                const int cap=6*1024*1024;
                bool reset=c.Offset<0 || c.Offset>size || size-c.Offset>cap;
                long start=reset ? Math.Max(0,size-cap) : c.Offset;
                int carry=reset ? 0 : c.Tail.Length;
                byte[] data=new byte[(int)(size-start)+carry];
                if(carry>0) Buffer.BlockCopy(c.Tail,0,data,0,carry);
                stream.Position=start;
                int n=carry;
                while(n<data.Length) {
                    int read=stream.Read(data,n,data.Length-n);
                    if(read==0) break;
                    n+=read;
                }
                int first=0;
                for(int k=0;k<n;k++) {
                    if(data[k]!=10) continue;
                    if(k-first<=32768) {
                        var entry=Parse(Encoding.UTF8.GetString(data,first,k-first));
                        if(entry!=null) items.Add(entry);
                    }
                    first=k+1;
                }
                c.Tail=new byte[n-first>32768 ? 0 : n-first];
                if(c.Tail.Length>0) Buffer.BlockCopy(data,first,c.Tail,0,c.Tail.Length);
                c.Offset=start+n-carry;
            }
        }
        public void Poll(DateTime now) {
            Warning="";
            try {
                if(now>=nextScan || (nextScan-now).TotalSeconds>5) {
                    nextScan=now.AddSeconds(2);
                    var logs=new DirectoryInfo(DirectoryPath).EnumerateFiles("*Player*.log")
                        .Where(f=>f.Name.IndexOf("CrashHandler",StringComparison.OrdinalIgnoreCase)<0)
                        .OrderByDescending(f=>f.LastWriteTimeUtc).Take(LastCheck==DateTime.MinValue?32:8).ToArray();
                    foreach(string old in cursors.Keys.ToArray()) if(!logs.Any(f=>f.FullName==old)) cursors.Remove(old);
                    foreach(var f in logs) {
                        Cursor c;
                        if(!cursors.TryGetValue(f.FullName,out c) || c.Creation!=f.CreationTimeUtc)
                            cursors[f.FullName]=new Cursor {Creation=f.CreationTimeUtc};
                    }
                }
                var batch=new List<Signal>(); int readable=0;
                foreach(var pair in cursors) {
                    try { ReadNew(pair.Key,pair.Value,batch); readable++; }
                    catch(IOException) {} catch(UnauthorizedAccessException) {}
                }
                foreach(var s in batch.OrderBy(x=>x.At)) if(s.At<=now.AddSeconds(5)) Accept(s);
                if(readable==0) Warning=cursors.Count==0 ? "Waiting for a Roblox Player log" : "Cannot read Player logs. Retrying";
                LastCheck=now;
            } catch(DirectoryNotFoundException) { Warning="Waiting for Roblox to create its log folder"; }
              catch(UnauthorizedAccessException) { Warning="Access to the Roblox log folder was denied"; }
              catch(IOException) { Warning="Cannot read the log folder. Retrying"; }
        }
    }
}
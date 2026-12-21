using System;
using System.IO;
using System.Text;
using System.Linq;
using SolWatch;
class Checks {
 static void Expect(bool b,string label) {if(!b) throw new Exception(label); Console.WriteLine("PASS   "+label);}
 static string Log(DateTime t,string name) {return t.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")+",23,1,6,Info [FLog::CreatorOutput] [BloxstrapRPC] {\"command\":\"SetRichPresence\",\"data\":{\"state\":\"Equipped NULL\",\"smallImage\":{\"hoverText\":\"Sol's RNG\"},\"largeImage\":{\"hoverText\":\""+name+"\"}}}\r\n";}
 static void Main() {
   var r=new Radar(Radar.DefaultFolder());
   DateTime t=DateTime.UtcNow;
   r.Poll(t);
   Console.WriteLine("Current feed: "+r.Reports+" reports, "+r.RareTransitions+" rare starts. "+r.Warning);
   Console.WriteLine("Available history: "+r.Filter(0).Count()+" spawns, "+r.Filter(1).Count()+" rare, "+r.Filter(2).Count()+" changes");
   Console.WriteLine("Concert history: "+r.Filter(3).Count()+" events. "+String.Join(", ",Radar.Concerts.Select(n=>n+" "+r.Filter(3).Count(x=>x.Name==n))));
   if(r.Current!=null)Console.WriteLine("Last known: "+r.Current.Name+" at "+r.LastReport.ToLocalTime());
   foreach(var e in r.Recent)Console.WriteLine("History: "+e.At.ToLocalTime()+" "+e.Name);
   Console.WriteLine("Alarm due now? "+(r.TakeAlert(t)!=null));
   int real=0, alarms=0, nulls=0, nullAlarms=0;
   if(Directory.Exists(r.DirectoryPath))foreach(var file in Directory.GetFiles(r.DirectoryPath,"*Player*.log")) {
     var replay=new Radar(r.DirectoryPath);
     using(var sr=new StreamReader(new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))) while(!sr.EndOfStream) {
       string line=sr.ReadLine();
       var s=replay.Parse(line);if(s==null)continue;
       replay.Accept(s);
       if(s.Name=="NULL")nulls++;
       if(replay.TakeAlert(s.At)!=null){alarms++;if(s.Name=="NULL")nullAlarms++;}
     }
     real+=replay.RareTransitions;
   }
   Console.WriteLine("Replay: "+real+" rare starts, "+alarms+" alerts. "+nulls+" NULL entries, "+nullAlarms+" separate NULL alerts.");
   Expect(alarms<=real,"at most one alarm per rare transition");
   var d=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"fixture-"+Guid.NewGuid().ToString("N")));
   string f=Path.Combine(d.FullName,"live_Player_1.log");
   try {
    var quiet=new Radar(d.FullName);
    quiet.Accept(new Signal("WINDY",t)); Expect(quiet.TakeAlert(t)==null && quiet.Timeline.Count==1,"ordinary biome is quiet but recorded");
    quiet.Accept(new Signal("NULL",t.AddSeconds(1))); Expect(quiet.TakeAlert(t.AddSeconds(1))!=null,"first rare alert");
    quiet.Accept(new Signal("NORMAL",t.AddSeconds(2))); quiet.Accept(new Signal("NULL",t.AddSeconds(60)));
    Expect(quiet.TakeAlert(t.AddSeconds(60))==null && quiet.Current.Name=="NULL" && quiet.Timeline[0].Name=="NULL","repeat suppressed but detection retained");
    Expect(quiet.TakeAlert(t.AddMilliseconds(60500))==null,"suppressed alert is not delayed");
    quiet.Accept(new Signal("GLITCHED",t.AddMilliseconds(60500))); Expect(quiet.TakeAlert(t.AddMilliseconds(60500))!=null,"different biome is not suppressed");
    quiet.Accept(new Signal("NULL",t.AddSeconds(61))); Expect(quiet.TakeAlert(t.AddSeconds(61))!=null,"same biome alerts at 60 seconds");
    var disabled=new Radar(d.FullName); disabled.Enabled[0]=false; disabled.Accept(new Signal("NULL",t));
    Expect(disabled.TakeAlert(t)==null,"disabled rare alert is quiet");
    disabled.Accept(new Signal("NORMAL",t.AddSeconds(1))); disabled.Enabled[0]=true; disabled.Accept(new Signal("NULL",t.AddSeconds(2)));
    Expect(disabled.TakeAlert(t.AddSeconds(2))!=null,"disabled alert does not start cooldown");
    r=new Radar(d.FullName);File.WriteAllText(f,Log(t.AddSeconds(-200),"NULL")+Log(t.AddSeconds(-90),"NORMAL")+Log(t,"WINDY"));
    r.Poll(t);Expect(r.Current.Name=="WINDY"&&r.TakeAlert(t)==null,"no historic or regular alerts");
    var l=Log(t.AddSeconds(2),"NULL");
    File.AppendAllText(f,l.Substring(0,80));r.Poll(t.AddSeconds(2));Expect(r.TakeAlert(t.AddSeconds(2))==null,"partial line pending");
    File.AppendAllText(f,l.Substring(80));r.Poll(t.AddSeconds(3));Expect(r.TakeAlert(t.AddSeconds(3))!=null && r.Remaining(t.AddSeconds(3))==98,"complete NULL, correct clock");
    File.AppendAllText(f,Log(t.AddSeconds(20),"NULL"));r.Poll(t.AddSeconds(20));
    Expect(r.TakeAlert(t.AddSeconds(20))==null && r.Remaining(t.AddSeconds(20))==81,"repeat does not restart clock");
    Expect(r.Remaining(t.AddSeconds(101))==0,"99 second expiry");
    var other=Log(t,"NULL").Replace("Sol's RNG","Other Game");
    Expect(r.Parse(other)==null && r.Parse(Log(t,"NULL?"))==null && r.Parse("NULL")==null,"ignore other games, aura state, unrelated NULL");
    foreach(var b in Radar.Targets) {
      r=new Radar(d.FullName);r.Accept(r.Parse(Log(t,b)));Expect(r.TakeAlert(t)!=null&&r.TakeAlert(t)==null,"dedup "+b);
    }
    r=new Radar(d.FullName);r.Enabled[0]=false;r.Poll(t.AddSeconds(23));Expect(r.TakeAlert(t.AddSeconds(23))==null,"disabled target silent");
    string second=Path.Combine(d.FullName,"new_Player_2.log");
    File.WriteAllText(second,Log(t.AddSeconds(24),"SINGULARITY"));r.Poll(t.AddSeconds(26));Expect(r.TakeAlert(t.AddSeconds(26)).Name=="SINGULARITY","rejoin in new log");
    File.WriteAllText(second,Log(t.AddSeconds(27),"NORMAL").TrimEnd()+"\n");r.Poll(t.AddSeconds(27));Expect(r.Current.Name=="NORMAL","truncated file reset");
    File.Delete(second);
    string cache=Path.Combine(d.FullName,"biomes.tsv");
    var h=new Radar(d.FullName);
    h.Enabled[0]=false;
    string[] events={"NORMAL","RAINY","RAINY","NORMAL","NULL","GLITCHED","NORMAL"};
    var start=t.AddHours(-1);
    for(int i=0;i<events.Length;i++) {
        h.Accept(h.Parse(Log(start.AddSeconds(i),events[i])));
        if(i==4)Expect(h.TakeAlert(start.AddSeconds(i))==null,"muted history entry is silent");
    }
    Expect(h.Filter(0).Select(x=>x.Name).SequenceEqual(new[]{"GLITCHED","NULL","RAINY"}),"spawns hide NORMAL and skip repeated reports");
    Expect(h.Filter(1).Select(x=>x.Name).SequenceEqual(new[]{"GLITCHED","NULL"}),"rare view includes muted biomes");
    Expect(h.Filter(2).Count()==6 && h.Timeline[4].At==h.Parse(Log(start.AddSeconds(1),"RAINY")).At,"all changes retain first report times");
    h.SaveHistory(cache);
    h.SaveHistory(cache);
    var restored=new Radar(d.FullName);
    restored.Restore(cache);
    Expect(restored.Current==null && restored.TakeAlert(t)==null && restored.Timeline.Count==6,"cache restored as history only");
    for(int i=0;i<events.Length;i++)restored.Accept(restored.Parse(Log(start.AddSeconds(i),events[i])));
    Expect(restored.Timeline.Select(x=>x.At).SequenceEqual(h.Timeline.Select(x=>x.At)),"replaying overlapping logs keeps exact list");
    restored.Accept(new Signal("RAINY",t.AddSeconds(-1)));
    Expect(restored.Filter(0).Count()==4,"same biome after NORMAL is a new spawn");
    for(int i=0;i<1100;i++)h.Accept(new Signal(i%2==0?"WINDY":"NORMAL",start.AddSeconds(10+i)));
    h.SaveHistory(cache);
    restored=new Radar(d.FullName);restored.Restore(cache);
    for(int i=0;i<1100;i++)restored.Accept(new Signal(i%2==0?"WINDY":"NORMAL",start.AddSeconds(10+i)));
    Expect(restored.Timeline.Count==1000 && restored.Timeline.Select(x=>x.At).SequenceEqual(h.Timeline.Select(x=>x.At)),"newest 1000 changes survive restart and replay");
    var concerts=new Radar(d.FullName);
    string[] jp={"唱","踊","ビバリウム","モンストロ","うっせぇわ"};
    for(int i=0;i<5;i++){
        DateTime at=t.AddHours(-2).AddMinutes(2*i);
        concerts.Accept(concerts.Parse(Log(at,jp[i])));
        concerts.Accept(concerts.Parse(Log(at.AddSeconds(1),Radar.Concerts[i])));
        Expect(concerts.Current.Name==Radar.Concerts[i] && concerts.Transitions==i+1 && concerts.TakeAlert(at.AddSeconds(2))==null,"concert names merge and stay silent: "+Radar.Concerts[i]);
    }
    Expect(concerts.Parse(Log(t,"Ussewa")).Name=="USSEEWA"&&concerts.Parse(Log(t,"Showtime"))==null,"accept Ussewa alias and ignore unrelated titles");
    Expect(concerts.Filter(3).Count()==5&&concerts.Filter(1).Count()==0&&concerts.Filter(0).Count()==5,"concert filter excludes rare alerts");
    concerts.SaveHistory(cache);
    var reopened=new Radar(d.FullName);reopened.Restore(cache);
    Expect(reopened.Filter(3).Select(x=>x.Name).SequenceEqual(Radar.Concerts.Reverse()),"all five concerts survive restart");
    reopened.Accept(reopened.Parse(Log(t,"NULL")));
    Expect(reopened.TakeAlert(t)!=null&&reopened.Filter(3).Count()==5,"rare alarms still work after a concert");
    File.Delete(cache);
   } finally { File.Delete(f);if(!d.EnumerateFileSystemInfos().Any())d.Delete(); }
 }
}
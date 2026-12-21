using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using SolWatch;
using System.Windows.Forms;
using System.Threading;
class OcrTest {
 static void Expect(bool b,string detail){Console.WriteLine((b?"PASS":"FAIL")+"  "+detail); if(!b) Environment.ExitCode=1;}
 static void Check(string text,string expected,Color ink) {
  using(var im=new Bitmap(1000,370,PixelFormat.Format32bppRgb))
  using(var g=Graphics.FromImage(im))
  using(var brush=new SolidBrush(ink))
  using(var font=new Font("Segoe UI",23,FontStyle.Bold,GraphicsUnit.Pixel)){
     g.Clear(Color.FromArgb(15,22,47));
     g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
     g.DrawString(text,font,brush,27,120);
     string got=Merchant.Recognize(im);
     Expect(got==expected,text+" -> "+(got??"silent"));
  }
 }
 static string[] screenshot = {
  "[Merchant]: Rin has arrived on the island!!",
  "[Rainy]: Strong winds and showers sweep through the",
  "world..",
  "[Tip]: Get Lucky",
  "[Windy]: A refreshing and cool wind passes through the",
  "world..",
  "[Tip]: Did you know? Potions give you some boosts."
 };
 static Notice Replay(string[] lines,string notification=null) {
  using(var frame=new Bitmap(1920,1009,PixelFormat.Format32bppRgb))
  using(var g=Graphics.FromImage(frame))
  using(var font=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel)) {
     g.Clear(Color.FromArgb(12,21,33));g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
     for(int i=0;i<lines.Length;i++){
        var s=lines[i];
        g.DrawString(s,font,s.StartsWith("[Merchant]")?Brushes.Orange:s.StartsWith("[Tip]")?Brushes.LightGreen:Brushes.CornflowerBlue,14,120+20*i);
     }
     if(notification!=null)g.DrawString(notification,font,Brushes.White,1410,805);
     return Merchant.ReadRegions(IntPtr.Zero,1920,1009,frame);
  }
 }

 [STAThread] static void Main() {
  var stale=Replay(screenshot);
  Expect(stale.Name==null&&stale.ChatUpdated,"older Rin above Rainy, Windy and tips stays silent");
  var fresh=Replay(new[]{screenshot[0]});
  Expect(fresh.Name=="RIN"&&!fresh.Banner,"newest merchant still recognized");
  var both=Replay(new[]{screenshot[0],"[Tip]: Get Lucky","[Merchant]: Jester has arrived on the island!!"});
  Expect(both.Name=="JESTER","newer Jester wins over old Rin");
  var separate=Replay(screenshot,"Jester has arrived on the island!");
  Expect(separate.Name=="JESTER"&&separate.Banner,"notification is independent of older chat");
  Expect(Merchant.Inspect(new[]{"[Visitor]: Rin has arrived on the island!!"},new string[0]).Name==null,"player claim ignored");
  Expect(Merchant.Inspect(new[]{"[Merchant]: Jester has","arrived on the island!"},new string[0]).Name=="JESTER","wrapped announcement");
  Expect(Merchant.Inspect(new[]{"[Merchant]: Rin has"},new[]{"arrived on the island!"}).Name==null,"never join distinct regions");
  var start=new DateTime(2026,12,21,7,44,13,DateTimeKind.Utc);
  DateTime seen;
  var gate=new MerchantGate();
  Expect(!gate.Confirm(fresh,start,out seen)&&gate.Confirm(fresh,start.AddSeconds(1.5),out seen)&&seen==start,"chat confirms on second scan, keeps initial timestamp");
  gate.Confirm(new Notice("Restore Roblox"),start.AddMinutes(2),out seen);
  gate.Confirm(new Notice("Empty"),start.AddMinutes(5),out seen);
  Expect(!gate.Confirm(fresh,start.AddMinutes(8),out seen)&&!gate.Confirm(fresh,start.AddSeconds(482),out seen),"eight-minute blind gap does not duplicate Rin");
  gate.Confirm(stale,start.AddSeconds(485),out seen);
  gate.Confirm(stale,start.AddSeconds(487),out seen);
  Expect(!gate.Confirm(both,start.AddSeconds(490),out seen)&&gate.Confirm(both,start.AddSeconds(492),out seen),"Jester independent of Rin cooldown");
  Expect(!gate.Confirm(fresh,start.AddSeconds(520),out seen)&&gate.Confirm(fresh,start.AddSeconds(522),out seen),"fresh Rin after chat advanced");
  gate=new MerchantGate();
  Expect(gate.Confirm(separate,start,out seen)&&!gate.Confirm(separate,start.AddSeconds(1),out seen),"banner can alert immediately once");
  gate=new MerchantGate();
  Expect(!gate.Confirm(fresh,start,out seen)&&!gate.Confirm(stale,start.AddSeconds(2),out seen)&&!gate.Confirm(fresh,start.AddSeconds(4),out seen),"one-frame OCR match does not alert");

  Check("[Merchant]: Rin has arrived on the island...", "RIN", Color.LightPink);
  Check("[Merchant]: Jester has arrived on the island!", "JESTER", Color.Violet);
  Check("[Merchant]: Mari has arrived on the island...",null,Color.White);
  Check("Rin has left the island.",null,Color.White);
  Check("Jester has departed.",null,Color.White);
  Check("I hope Rin has spawned!",null,Color.White);
  Check("The merchant Jester has appeared!","JESTER",Color.White);
  foreach(string trader in new[]{"Jester","Rin"})using(var frame=new Bitmap(1920,1009,PixelFormat.Format32bppRgb))
   using(var g=Graphics.FromImage(frame))using(var font=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel)) {
     g.Clear(Color.FromArgb(18,24,54));g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
     g.DrawString("[Merchant]: "+trader+" has arrived on the island...",font,Brushes.Plum,32,183);
     var result=Merchant.ReadRegions(IntPtr.Zero,1920,1009,frame);
     Expect(result.Name==trader.ToUpperInvariant(),"1920x1009 simulated Roblox region "+trader);
   }
  Console.WriteLine(Task.Run<Notice>(()=>Merchant.Scan()).Result.State);
 }
}
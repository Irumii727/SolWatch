using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Threading;

namespace SolWatch {
    static class VisualTests {
        static void Verify(bool pass,string description){
            if(!pass)throw new InvalidOperationException(description);
            Console.WriteLine("PASS  "+description);
        }
        static byte[] Paint(Control c){
            using(var bitmap=new Bitmap(c.Width,c.Height))using(var buffer=new MemoryStream()){
                c.DrawToBitmap(bitmap,c.ClientRectangle);
                bitmap.Save(buffer,System.Drawing.Imaging.ImageFormat.Png);
                return buffer.ToArray();
            }
        }
        [STAThread] static void Main(){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Style.Motion=true;
            using(var form=new Form{ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-12000,-12000),ClientSize=new Size(514,140)}){
                var s=new Scene{Subject="RAINY",Kicker="LAST REPORTED BIOME",Bounds=form.ClientRectangle};
                form.Controls.Add(s);
                form.Show();Application.DoEvents();
                var a=Paint(s);Thread.Sleep(120);Application.DoEvents();
                Verify(s.Animating&&!a.SequenceEqual(Paint(s)),"animated weather changes between frames");
                form.Hide();Application.DoEvents();
                Verify(!s.Animating,"hidden scene stops its frame timer");
                form.Show();Application.DoEvents();
                Verify(s.Animating,"visible scene resumes animation");
                Style.Motion=false;s.Redraw();
                a=Paint(s);Thread.Sleep(100);Application.DoEvents();
                Verify(!s.Animating&&a.SequenceEqual(Paint(s)),"motion disabled gives identical frames");
                s.Subject="NULL";s.Clock="01:39";s.Fraction=1;s.Redraw();a=Paint(s);
                s.Clock="01:38";s.Fraction=.99f;s.Redraw();
                Verify(!s.Animating&&!a.SequenceEqual(Paint(s)),"countdown updates with motion off");
                Style.Motion=true;s.Running=false;s.Redraw();
                Verify(!s.Animating,"paused scene stops its timer");
                foreach(string name in Radar.Targets.Concat(new[]{"RIN","JESTER","WINDY","SNOWY","NORMAL","WAITING"})){
                    s.Subject=name;s.Redraw();Paint(s);
                }
                Console.WriteLine("PASS  rare, weather and merchant themes render");
                s.Running=true;s.Freeze=1;s.Subject="NORMAL";s.Redraw();Paint(s);
                foreach(string name in Radar.Targets.Concat(Radar.Concerts).Concat(new[]{"RIN","JESTER"})){
                    s.Subject=name;Paint(s);Verify(s.Fading,"transition into "+name);
                    s.Freeze+=1;a=Paint(s);
                    s.Freeze+=.7;
                    Verify(!s.Fading&&!a.SequenceEqual(Paint(s)),name+" animation continues after fade");
                }
                s.Subject="NULL";Paint(s);Style.Motion=false;s.Redraw();a=Paint(s);
                s.Freeze+=3;
                Verify(!s.Fading&&a.SequenceEqual(Paint(s)),"turning off motion cancels a transition");
                Style.Motion=true;s.Freeze+=.2;
                for(int j=0;j<12;j++){
                    s.Freeze+=2.6;a=Paint(s);
                    Verify(a.Length>1000,"NULL caption cycle frame "+j);
                }
                using(var gallery=new Gallery(null)){
                    gallery.StartPosition=FormStartPosition.Manual;gallery.Location=new Point(-12000,-12000);gallery.ShowInTaskbar=false;
                    gallery.Show();Application.DoEvents();
                    for(int i=0;i<13;i++){gallery.Choose(i);Paint(gallery);}
                    Verify(gallery.Controls.OfType<Button>().Count()==13,"silent gallery renders all thirteen choices");
                }
            }
            var radar = new Radar(null);
            radar.Enabled[1] = false;
            radar.Timeline.Add(new Signal(Radar.Targets[1], DateTime.UtcNow));
            using (var cards = new Watch.BiomeCards(radar, null)) {
                cards.StartPosition = FormStartPosition.Manual; cards.Location = new Point(-12000,-12000); cards.ShowInTaskbar = false;
                cards.Show(); Application.DoEvents();
                var art = cards.Controls.OfType<Scene>().Single();
                foreach (string name in Radar.Targets) { cards.Controls.OfType<Button>().Single(b => b.Text == name).PerformClick(); Verify(art.Subject == name, "card selection " + name); Paint(cards); }
                cards.Controls.OfType<Button>().Single(b => b.Text == Radar.Targets[1]).PerformClick();
                Verify(cards.Controls.OfType<Label>().Single(l => l.Left == 296 && l.Top == 380).Text == "Disabled", "card alert state");
                Verify(cards.Controls.OfType<Label>().Single(l => l.Left == 34 && l.Top == 440).Text == "1", "card local history count");
                Verify(cards.Controls.OfType<Label>().Single(l => l.Left == 34 && l.Top == 380).Text == Style.Clock(Radar.Seconds[1]), "card timer");
            }
        }
    }
}
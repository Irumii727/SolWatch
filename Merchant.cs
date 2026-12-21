using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Globalization;

namespace SolWatch {
    public sealed class Notice {
        public string State,Name;
        public Notice(string state,string name=null){State=state;Name=name;}
        public bool ChatUpdated;
        public bool Banner;
    }

    // Rearm only after seeing actual chat progress. Hidden windows, faded chat,
    // pauses and OCR errors do not count as evidence that the merchant left.
    internal sealed class MerchantGate {
        sealed class State {
            internal DateTime last=DateTime.MinValue;
            internal bool armed=true;
            internal int updates;
        }
        readonly State rin=new State(),jester=new State();
        string pending;
        DateTime first;
        static void Advance(State state,bool advanced){
            if(!advanced){state.updates=0;return;}
            if(state.updates<2)state.updates++;
            if(state.updates>=2)state.armed=true;
        }
        public bool Confirm(Notice screen,DateTime at,out DateTime spotted){
            spotted=at;
            string name=screen.Name;
            Advance(rin,screen.ChatUpdated&&name!="RIN");
            Advance(jester,screen.ChatUpdated&&name!="JESTER");
            if(name!="RIN"&&name!="JESTER"){pending=null;return false;}
            var state=name=="RIN"?rin:jester;
            if(!state.armed||(at-state.last).TotalMinutes<4){
                // A reappearing old line during cooldown must not ring at expiry.
                state.armed=false;pending=null;return false;
            }
            if(!screen.Banner){
                if(pending!=name||at<first||(at-first).TotalSeconds>5){
                    first=at;pending=name;return false;
                }
                spotted=first;
            }
            state.last=spotted;state.armed=false;pending=null;
            return true;
        }
    }

    public static class Merchant {
        [StructLayout(LayoutKind.Sequential)]
        struct Rect {public int l,t,r,b;}
        [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rect r);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point point);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flags);
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
        static OcrEngine engine;
        // Require an arrival phrase near a merchant name. Ignore other NPCs and departure notices.
        public static string Match(string text) {
            string s=Regex.Replace(text.ToUpperInvariant(),@"[^A-Z0-9]+"," ").Trim();
            if(s.Length==0) return null;
            var found=Regex.Matches(s,@"\b(RIN|R1N|JESTER)\b(?: (?:THE|A|BLACK|RARE|TRAVELING|TRAVELLING|MERCHANT|TALISMAN|HAS|HAVE|IS|JUST|NOW|FINALLY|BEEN)){0,6} (?:ARRIVED|ARRIVES|SPAWNED|APPEARED|HERE|VISITING|LANDED|PRESENT|COME|ON THE ISLAND)\b");
            string name=null;
            foreach(Match m in found) {
                var prefix=s.Substring(Math.Max(0,m.Index-40),Math.Min(40,m.Index));
                if(Regex.IsMatch(prefix,@"\b(?:WHEN|IF|DID|HAS|THINK|HOPE|WISH|UNTIL|BEFORE|AFTER|SAY|SAID) $"))continue;
                name=m.Groups[1].Value;
            }
            if(name==null) {
                var alert=Regex.Match(s,@"\b(?:MERCHANT (?:ARRIVAL|ARRIVED|SPAWNED|APPEARED)|(?:ARRIVAL OF|NEW) MERCHANT) (RIN|R1N|JESTER)\b");
                if(alert.Success)name=alert.Groups[1].Value;
            }
            return name=="R1N"?"RIN":name;
        }
        static IntPtr Roblox() {
            foreach(var exe in new[]{"RobloxPlayerBeta","Windows10Universal","RobloxPlayer"}) {
                IntPtr found=IntPtr.Zero;
                foreach(var p in Process.GetProcessesByName(exe))using(p){
                    try {
                        if(p.MainWindowHandle!=IntPtr.Zero && IsWindowVisible(p.MainWindowHandle) &&
                           p.MainWindowTitle.IndexOf("Roblox",StringComparison.OrdinalIgnoreCase)>=0) found=p.MainWindowHandle;
                    }catch(InvalidOperationException){}
                }
                if(found!=IntPtr.Zero)return found;
            }
            return IntPtr.Zero;
        }

        // Only accept a system announcement at the newest recognizable chat position.
        // The notification crop is independent and never completes a partial chat line.
        static readonly Regex ChatLabel=new Regex(
            @"^\s*(?:[\[\(\{][^\]\)\}\r\n]{1,32}[\]\)\}]|[\[\(\{]?(?:MERCHANT|TIP|RAINY|WINDY|SNOWY|NORMAL|STARFALL|SAND STORM|CORRUPTION|HELL|HEAVEN|NULL|GLITCHED|SINGULARITY|CYBERSPACE|DREAMSPACE|THE RADIANT FOREST)\b|[A-Z0-9_]{1,20}\s*:)",RegexOptions.IgnoreCase);
        static readonly Regex SystemMerchant=new Regex(@"^\s*[^a-z0-9]*(?:THE\s+)?MERCHANT\b",RegexOptions.IgnoreCase);
        static string FindBanner(string[] lines){
            for(int i=lines.Length-1;i>=0;i--){
                string hit=Match(lines[i]);
                if(hit==null&&i>0)hit=Match(lines[i-1]+" "+lines[i]);
                if(hit!=null)return hit;
            }
            return null;
        }
        internal static Notice Inspect(string[] chat,string[] banner){
            string fresh=FindBanner(banner);
            if(fresh!=null)return new Notice("Merchant notification",fresh){Banner=true};
            var result=new Notice("Reading Roblox • keep chat open");
            for(int i=chat.Length-1;i>=0;i--){
                string line=chat[i].Trim();
                if(!ChatLabel.IsMatch(line))continue;
                if(SystemMerchant.IsMatch(line)){
                    string full=line+(i+1<chat.Length?" "+chat[i+1]:"");
                    result.Name=Match(full);
                    if(result.Name==null && !Regex.IsMatch(full,@"(?i)\b(?:MARI|DEPARTED|LEFT)\b"))return result;
                }
                result.ChatUpdated=true;
                break;
            }
            return result;
        }
        public static string Recognize(Bitmap crop) {return ReadText(crop,0).Name;}
        static Notice ReadText(Bitmap crop,double divider) {
            if(engine==null)engine=OcrEngine.TryCreateFromLanguage(new Language("en-US")) ?? OcrEngine.TryCreateFromUserProfileLanguages();
            if(engine==null) throw new NotSupportedException();
            var area=new Rectangle(0,0,crop.Width,crop.Height);
            var data=crop.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            byte[] pixels=new byte[crop.Width*crop.Height*4];
            try {Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{crop.UnlockBits(data);}
            using(var bitmap=new SoftwareBitmap(BitmapPixelFormat.Bgra8,crop.Width,crop.Height,BitmapAlphaMode.Ignore)){
                bitmap.CopyFromBuffer(pixels.AsBuffer());
                var op=engine.RecognizeAsync(bitmap).AsTask();
                if(!op.Wait(6000))throw new TimeoutException();
                var ordered=op.Result.Lines.Where(l=>l.Words.Count!=0)
                    .OrderBy(l=>l.Words[0].BoundingRect.Y).ToArray();
                var chat=ordered.Where(l=>l.Words[0].BoundingRect.Y<divider).Select(l=>l.Text).ToArray();
                var banner=ordered.Where(l=>l.Words[0].BoundingRect.Y>=divider).Select(l=>l.Text).ToArray();
                return Inspect(chat,banner);
            }
        }
        static bool HasImage(Bitmap b) {
            int low=255,high=0;
            for(int y=4;y<b.Height;y+=16)for(int x=4;x<b.Width;x+=17) {
                var c=b.GetPixel(x,y); int n=(c.R+c.G+c.B)/3;
                high=Math.Max(high,n);low=Math.Min(low,n);
            }
            return high-low>18;
        }
        internal static Notice ReadRegions(IntPtr h,int w,int height,Bitmap frame) {
            int cw=Math.Min(w,Math.Max(440,(int)(w*.38))), top=Math.Min(height,(int)(height*.45)), bottom=(int)(height*.31);
            Point pos=new Point(0,0);
            if(frame==null && !ClientToScreen(h,ref pos))return new Notice("Can't see Roblox");
            int spacer=15;
            using(var regions=new Bitmap(cw,top+bottom+spacer,PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(regions)){
                    g.Clear(Color.Black);
                    var a=new Rectangle(0,0,cw,top);var b=new Rectangle(w-cw,height-bottom,cw,bottom);
                    if(frame!=null) {
                        g.DrawImage(frame,new Rectangle(0,0,cw,top),a,GraphicsUnit.Pixel);
                        g.DrawImage(frame,new Rectangle(0,top+spacer,cw,bottom),b,GraphicsUnit.Pixel);
                    } else {
                        if(h!=GetForegroundWindow() || GetAncestor(WindowFromPoint(new Point(pos.X+cw/2,pos.Y+top/2)),2)!=h ||
                           GetAncestor(WindowFromPoint(new Point(pos.X+w-cw/2,pos.Y+height-bottom/2)),2)!=h) return new Notice("Bring Roblox to front");
                        g.CopyFromScreen(pos.X,pos.Y,0,0,a.Size);
                        g.CopyFromScreen(pos.X+w-cw,pos.Y+height-bottom,0,top+spacer,b.Size);
                    }
                }
                if(!HasImage(regions)) return new Notice("No frame. Bring Roblox to front");
                double scale=Math.Min(2.0,Math.Min(1070.0/cw,1550.0/regions.Height));
                using(var scaled=new Bitmap((int)(cw*scale),(int)(regions.Height*scale),PixelFormat.Format32bppRgb)) {
                    using(var g=Graphics.FromImage(scaled)) {
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                        g.DrawImage(regions,new Rectangle(0,0,scaled.Width,scaled.Height));
                    }
                    return ReadText(scaled,(top+spacer/2.0)*scaled.Height/regions.Height);
                }
            }
        }
        public static Notice Scan() { return ScanWindow(Roblox()); }
        internal static Notice ScanWindow(IntPtr h){
            try {
                Rect size;
                if(h==IntPtr.Zero)return new Notice("Waiting for Roblox");
                if(IsIconic(h))return new Notice("Restore Roblox for merchant alerts");
                if(!GetClientRect(h,out size)||size.r<400||size.b<250||size.r>8000||size.b>5000)return new Notice("Check Roblox window size");
                // PrintWindow can read a covered Roblox window on supported graphics drivers.
                using(var frame=new Bitmap(size.r,size.b,PixelFormat.Format32bppRgb)) {
                    bool ok;
                    using(var g=Graphics.FromImage(frame)){
                        var dc=g.GetHdc();
                        try{ok=PrintWindow(h,dc,3);if(!ok)ok=PrintWindow(h,dc,1);}finally{g.ReleaseHdc(dc);}
                    }
                    if(ok && HasImage(frame)) {
                        Notice region=ReadRegions(h,size.r,size.b,frame);
                        if(!region.State.StartsWith("No frame"))return region;
                    }
                }
                return ReadRegions(h,size.r,size.b,null);
            }catch(NotSupportedException){return new Notice("Install English OCR in Windows");}
             catch(Exception){return new Notice("OCR unavailable • retrying");}
        }
    }
}
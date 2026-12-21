using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

namespace SolWatch {
    class NightForm : Form {
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int length);
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            int dark=1;
            DwmSetWindowAttribute(Handle,20,ref dark,4);
        }
    }
    sealed class FeedLight:Label {
        readonly Timer timer=new Timer{Interval=80};
        public FeedLight(){
            DoubleBuffered=true;
            timer.Tick+=delegate{if(!Visible||!Style.Motion||ForeColor!=Style.Mint)timer.Stop();Invalidate();};
        }
        protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(timer!=null)Sync();}
        public void Sync(){
            if(IsDisposed||Disposing)return;
            if(Visible&&Style.Motion&&ForeColor==Style.Mint)timer.Start();else timer.Stop();Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=Width-TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding).Width-16;
            float pulse=timer.Enabled?2+(float)Math.Sin(DateTime.UtcNow.TimeOfDay.TotalSeconds*3.2)*1.7f:1;
            using(var b=new SolidBrush(Color.FromArgb(51,ForeColor)))g.FillEllipse(b,x-5-pulse,11-pulse,10+2*pulse,10+2*pulse);
            using(var b=new SolidBrush(ForeColor))g.FillEllipse(b,x-3.5f,12.5f,7,7);
            Style.Write(g,Text,Font,ForeColor,ClientRectangle,true);
        }
    }
    static class Style {
        public static Color C(string value){return ColorTranslator.FromHtml("#"+value);}
        public static readonly Color Bg=C("0A0D18"), Card=C("141A2B"), Text=C("F4F6FF"), Muted=C("ABB6CF"),
            Mint=C("61F1CE"), Violet=C("B7A3FF"), Border=C("26314B"), Gold=C("FFCB79");
        public static readonly Color[] Colors={C("6AF8DB"),C("FF86BB"),C("C6A2FF"),C("66D5FF"),C("FFB072"),C("B1EF88")};
        static readonly Color[] SongColors={C("FFD570"),C("FF9052"),C("82CFFF"),C("F788E0"),C("FF627F")};
        public static Color For(string name){int song=Array.IndexOf(Radar.Concerts,name);if(song>=0)return SongColors[song];int i=Array.IndexOf(Radar.Targets,name);return name=="RIN" ? C("FFABC6") : name=="JESTER" ? C("D3ABFF") : i<0 ? Text : Colors[i];}
        public static bool Motion=SystemInformation.IsMenuAnimationEnabled;
        public static Font Font(float px,bool bold){return new Font(bold?"Segoe UI Semibold":"Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel);}
        public static Font Mono(float px){return new Font("Consolas",px,FontStyle.Regular,GraphicsUnit.Pixel);}
        public static Label Label(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false) {
            var l=new Label{AutoSize=false,Location=new Point(x,y),Size=new Size(w,h),Text=text,Font=size<=12?Mono(size):Font(size,bold),BackColor=Color.Transparent,
                ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            parent.Controls.Add(l);return l;
        }
        public static Button Button(Control p,string text,int x,int y,int w,int h,bool filled) {
            var b=new ActionButton{Text=text,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,BackColor=filled?Mint:Card,
                 ForeColor=filled?Bg:Text,Font=Font(15,true),Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
            p.Controls.Add(b);return b;
        }
        public static void Box(Graphics g,RectangleF r,float radius,Color fill,Color edge) {
            float d=2*radius;
            using(var path=new GraphicsPath()){
                path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);
                path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();
                if(fill.A>0)using(var b=new SolidBrush(fill))g.FillPath(b,path);
                if(edge.A>0)using(var p=new Pen(edge))g.DrawPath(p,path);
            }
        }
        public static float Display(Graphics g,string s,float x,float y,float height,float limit,Color ink){
            if(String.IsNullOrEmpty(s))return 0;
            using(var path=new GraphicsPath())
            using(var face=new Font("Arial Black",32,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(ink)){
                path.AddString(s,face.FontFamily,0,70,PointF.Empty,StringFormat.GenericTypographic);
                using(var tilt=new Matrix()){tilt.Shear(-.17f,0);path.Transform(tilt);}
                var r=path.GetBounds(); float w=Math.Min(limit,r.Width*height/r.Height*.93f);
                using(var m=new Matrix(r,new[]{new PointF(x,y),new PointF(x+w,y),new PointF(x,y+height)}))path.Transform(m);
                g.FillPath(b,path);return w;
            }
        }
        public static void Write(Graphics g,string s,Font f,Color c,Rectangle r,bool right=false) {
            TextRenderer.DrawText(g,s,f,r,c,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(right?TextFormatFlags.Right:TextFormatFlags.Left));
        }
        public static void Star(Graphics g,float x,float y,float r,Color color){
            using(var b=new SolidBrush(color))g.FillPolygon(b,new[]{new PointF(x,y-r),new PointF(x+r*.22f,y-r*.22f),
              new PointF(x+r*.77f,y),new PointF(x+r*.22f,y+r*.22f),new PointF(x,y+r),new PointF(x-r*.22f,y+r*.22f),new PointF(x-r*.77f,y),new PointF(x-r*.22f,y-r*.22f)});
        }
        public static void Halo(Graphics g,float x,float y,float r) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var old=g.Save(); g.TranslateTransform(x,y); g.RotateTransform(-30);
            using(var pen=new Pen(Mint,Math.Max(1.4f,r*.085f)))g.DrawEllipse(pen,-r,-r*.43f,2*r,.86f*r);
            g.RotateTransform(30);Star(g,0,0,r,Mint);g.Restore(old);
        }
        public static void Glyph(Graphics g,string s,float x,float y,Color c) {
            var state=g.Save();g.TranslateTransform(x,y);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(c,1.65f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var b=new SolidBrush(c)){
                switch(s){
                    case "SHOW":case "ODO":case "VIVARIUM":case "MONSTRUO":case "USSEEWA":
                        g.DrawLines(p,new[]{new Point(-3,5),new Point(-3,-5),new Point(6,-7),new Point(6,3)});
                        g.FillEllipse(b,-8,3,6,5);g.FillEllipse(b,1,1,6,5);break;
                    case "NULL":g.DrawEllipse(p,-7,-7,14,14);g.DrawLine(p,-7,7,7,-7);break;
                    case "GLITCHED":g.DrawLines(p,new[]{new Point(-7,-4),new Point(-3,-4),new Point(0,-8),new Point(-1,-1),new Point(6,-1),new Point(-2,8),new Point(-1,3),new Point(-7,3)});g.FillRectangle(b,4,-6,5,2);break;
                    case "DREAMSPACE":g.DrawArc(p,-7,-7,14,14,21,234);g.DrawArc(p,-2,-10,13,13,71,110);Star(g,5,-5,4,c);break;
                    case "CYBERSPACE":g.DrawPolygon(p,new[]{new Point(0,-8),new Point(7,-4),new Point(7,4),new Point(0,8),new Point(-7,4),new Point(-7,-4)});g.DrawLine(p,-7,-4,0,0);g.DrawLine(p,7,-4,0,0);g.DrawLine(p,0,0,0,8);break;
                    case "SINGULARITY":g.RotateTransform(-29);g.DrawEllipse(p,-9,-3,18,6);g.FillEllipse(b,-4,-4,8,8);g.DrawArc(p,-7,-7,14,14,211,114);break;
                    case "THE RADIANT FOREST":g.DrawPolygon(p,new[]{new Point(0,-8),new Point(5,-1),new Point(3,-1),new Point(7,5),new Point(-7,5),new Point(-3,-1),new Point(-5,-1)});g.DrawLine(p,0,5,0,8);break;
                    case "RIN":Star(g,0,0,9,c);Star(g,6,-6,3,c);Star(g,-6,5,2.5f,c);break;
                    case "JESTER":g.DrawLines(p,new[]{new Point(-5,4),new Point(-8,-5),new Point(-3,0),new Point(0,-7),new Point(3,0),new Point(8,-5),new Point(5,4),new Point(-5,4)});g.DrawLine(p,-4,7,4,7);break;
                    case "Pause":g.FillRectangle(b,-5,-6,3,12);g.FillRectangle(b,2,-6,3,12);break;
                    case "Hide to tray":g.DrawLine(p,0,-6,0,3);g.DrawLine(p,0,3,-4,-1);g.DrawLine(p,0,3,4,-1);g.DrawLine(p,-6,7,6,7);break;
                    case "Resume":case "Test NULL":g.FillPolygon(b,new[]{new Point(-4,-6),new Point(6,0),new Point(-4,6)});break;
                    default:Star(g,0,0,7,c);break;
                }
            }
            g.Restore(state);
        }
        public static string Clock(int seconds){return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");}
        public static string Age(DateTime dt) {
            if(dt==DateTime.MinValue)return "No biome reported yet";
            var a=DateTime.UtcNow-dt;
            if (a.TotalSeconds<3) return "just now";
            if (a.TotalMinutes<1) return (int)a.TotalSeconds+"s ago";
            if (a.TotalHours<1) return (int)a.TotalMinutes+" min ago";
            return dt.ToLocalTime().ToString("MMM d, h:mm tt");
        }

    }
    class ActionButton:Button {
        bool hover,down;
        public ActionButton(){DoubleBuffered=true;SetStyle(ControlStyles.UserPaint,true);}
        protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){hover=false;down=false;base.OnMouseLeave(e);Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            bool solid=BackColor==Style.Mint;
            var color=down?(solid?Style.C("4DD1BC"):Style.C("313C57")):hover?(solid?Style.C("98FFE5"):Style.Border):BackColor;
            bool monochrome=Parent.BackColor==Color.Black;
            if(monochrome)color=down?Color.DimGray:hover?Color.FromArgb(58,58,58):BackColor;
            Style.Box(g,new RectangleF(.5f,.5f,Width-1.5f,Height-1.5f),9,color,Focused&&ShowFocusCues?Color.White:monochrome?Color.DimGray:solid?color:Style.Border);
            bool glyph=Text=="Test NULL"||Text=="Pause"||Text=="Resume"||Text=="Hide to tray";
            var size=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding);
            if(glyph)Style.Glyph(g,Text,(Width-size.Width)/2-11,Height/2,ForeColor);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(glyph?11:0,0,Width,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);
        }
    }
    class Switch:CheckBox {
        public bool Tile;
        bool hover;
        float progress;
        readonly Timer slide=new Timer{Interval=16};
        public Switch(){
            DoubleBuffered=true;SetStyle(ControlStyles.UserPaint,true);
            slide.Tick+=delegate{float dest=Checked?1:0;progress+=Math.Sign(dest-progress)*Math.Min(.16f,Math.Abs(dest-progress));if(!Style.Motion||Math.Abs(dest-progress)<.01f){progress=dest;slide.Stop();}Invalidate();};
        }
        protected override void Dispose(bool disposing){if(disposing)slide.Dispose();base.Dispose(disposing);}
        protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);if(IsHandleCreated&&Visible&&Style.Motion)slide.Start();else progress=Checked?1:0;Invalidate();}
        protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){hover=false;base.OnMouseLeave(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);g.SmoothingMode=SmoothingMode.AntiAlias;
            bool focus=Focused&&ShowFocusCues;
            if(Tile||focus)Style.Box(g,new RectangleF(.5f,.5f,Width-1.5f,Height-1.5f),8,Tile?(hover?Style.C("1C263D"):Style.Card):Style.Bg,focus?Style.Mint:hover?Style.Muted:Style.Border);
            int y=Height/2;
            if(Tile)Style.Glyph(g,Text,21,y,Checked?ForeColor:Style.Muted);
            int x=Tile?Width-44:2,tx=Tile?39:42;
            var c=Checked?(Tile?ForeColor:Style.Mint):Style.C("394361");
            Style.Box(g,new RectangleF(x,y-8,32,16),8,c,Color.Transparent);
            using(var b=new SolidBrush(Checked?Style.Bg:Style.Muted))g.FillEllipse(b,x+2.5f+progress*16,y-5.5f,11,11);
            string label=Tile&&Text!="NULL"?System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(Text.ToLowerInvariant()):Text;
            Style.Write(g,label,Font,Checked||hover?Style.Text:Style.Muted,new Rectangle(tx,0,(Tile?x-4:Width)-tx,Height));
        }
    }
    // The landscape is cached. Only weather, star glints and reflections change each frame.
    sealed partial class Scene : Control {
        public string Subject="", Kicker="", Caption="", Clock="";
        public bool Running=true;
        public float Fraction=-1;
        public bool Archive;
        public double? Freeze=null;
        internal bool Animating {get{return frames.Enabled;}}
        Bitmap backdrop;
        string cached;
        Color accent;
        int cx,cy;
        readonly Timer frames=new Timer{Interval=50};
        readonly Font small=Style.Mono(13),body=Style.Font(14,false),clockFont=Style.Mono(15);
        readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
        public Scene(){
            DoubleBuffered=true;BackColor=Style.Bg;
            frames.Tick+=delegate{if(!Visible||!Style.Motion||!Running){frames.Stop();return;}Invalidate();};
        }
        Control host;
        void HostChanged(object sender,EventArgs e){Redraw();}
        protected override void OnParentChanged(EventArgs e){
            if(host!=null)host.VisibleChanged-=HostChanged;
            base.OnParentChanged(e);
            host=Parent;
            if(host!=null)host.VisibleChanged+=HostChanged;
            Redraw();
        }
        public void Redraw(){
            if(IsDisposed||Disposing)return;
            if(!Style.Motion||!Running||!Visible)EndFade();
            AccessibleName=Kicker+" "+Subject+" "+Caption+" "+Clock;
            if(Visible&&Style.Motion&&Running&&!Freeze.HasValue)frames.Start();else frames.Stop();
            Invalidate();
        }
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(frames!=null)Redraw();}
        protected override void Dispose(bool disposing){
            if(disposing){EndFade();code.Dispose();whisper.Dispose();if(host!=null)host.VisibleChanged-=HostChanged;frames.Dispose();small.Dispose();body.Dispose();clockFont.Dispose();if(backdrop!=null)backdrop.Dispose();}
            base.Dispose(disposing);
        }
        static void Pine(Graphics g,Brush brush,float x,float y,float h){
            g.FillRectangle(brush,x-h*.024f,y-h*.8f,h*.048f,h*.8f);
            for(int i=0;i<5;i++){
                float w=h*(.073f+i*.022f),top=y-h+h*.133f*i;
                g.FillPolygon(brush,new[]{new PointF(x,top),new PointF(x+w,top+h*.34f),new PointF(x,top+h*.29f),new PointF(x-w,top+h*.34f)});
            }
        }
        void Build(){
            if(backdrop!=null)backdrop.Dispose();
            cached=Subject;
            int w=Width,h=Height;cx=(int)(w*.78);cy=(int)(h*.41);
            backdrop=new Bitmap(w,h);
            accent=Style.For(Subject);
            if(accent==Style.Text)accent=Subject=="RAINY"?Style.C("6FAFFF"):Subject=="SNOWY"?Style.C("B5EAFF"):Subject=="HELL"||Subject=="SAND STORM"?Style.C("FFAF76"):Subject=="WINDY"?Style.Mint:Style.C("87CBFF");
            if(Radar.Concert(Subject)||Radar.Rare(Subject)||Subject=="RIN"||Subject=="JESTER"){
                if(Subject=="NULL")accent=Color.White;
                using(var stage=Graphics.FromImage(backdrop)){stage.SmoothingMode=SmoothingMode.AntiAlias;MakeStage(stage);}
                return;
            }
            bool dark=false;
            using(var g=Graphics.FromImage(backdrop)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var rng=new Random(123);
                int line=(int)(h*.755f);
                using(var sky=new LinearGradientBrush(new Rectangle(0,0,w,line+1),Style.C("121734"),accent,90f)){
                    sky.InterpolationColors=new ColorBlend{Positions=new[]{0f,.44f,.82f,1f},Colors=new[]{Style.C("10142F"),dark?Style.C("234162"):Style.C("443C89"),accent,Style.C("FAD6DD")}};
                    g.FillRectangle(sky,0,0,w,line+1);
                }
                for(int i=0;i<165;i++){
                    float x=rng.Next(w),y=rng.Next(line),size=i%6==0?1.7f:.92f;
                    using(var b=new SolidBrush(Color.FromArgb(rng.Next(75,245),Style.Text)))g.FillEllipse(b,x,y,size,size);
                }
                var old=g.Save();g.TranslateTransform(cx,cy);
                float radius=Math.Min(h*.215f,34);
                for(int i=28;i>=1;i--)using(var b=new SolidBrush(Color.FromArgb(i<5?20:6,accent))){
                    float r=radius+i*1.6f;g.FillEllipse(b,-r,-r,2*r,2*r);
                }
                g.RotateTransform(-18);
                float a=radius*2.24f, b1=radius*.42f;
                using(var pen=new Pen(Color.FromArgb(160,accent),1.4f))g.DrawEllipse(pen,-a,-b1,a*2,2*b1);
                var disc=new RectangleF(-radius,-radius,radius*2,radius*2);
                using(var planet=new LinearGradientBrush(disc,dark?Style.C("050A1C"):Color.White,dark?Style.C("050A1C"):accent,72f)){
                    g.FillEllipse(planet,disc);
                    using(var p=new Pen(dark?accent:Color.FromArgb(210,Color.White),dark?2.5f:1))g.DrawEllipse(p,disc);
                }
                if(!dark){
                    var s=g.Save();using(var path=new GraphicsPath()){
                        path.AddEllipse(disc);g.SetClip(path);
                        using(var b=new SolidBrush(Color.FromArgb(52,Style.Violet)))foreach(int j in new[]{-13,-9,3,11,17})g.FillRectangle(b,-38,j,76,j<0?2:4);
                    }g.Restore(s);
                }
                using(var p=new Pen(Color.FromArgb(240,Color.White),2.2f))g.DrawArc(p,-a,-b1,a*2,2*b1,0,180);
                using(var p=new Pen(Color.FromArgb(175,accent),1))g.DrawArc(p,-a-7,-b1-4,a*2+14,2*b1+8,0,180);
                g.Restore(old);
                for(int layer=0;layer<3;layer++){
                    var pts=new List<PointF>{new PointF(0,line+1)};
                    for(int x=0;x<=w+5;x+=5){
                        double amp=Math.Min(1,Math.Abs(x-cx)/(w*.19));
                        double ridge=(.15+.055*Math.Sin(.062*x+layer*3)+.044*Math.Cos(.142*x+layer*4)+.13*amp)*h;
                        float y=(float)(line+layer*h*.067-ridge+rng.Next(-3,4));
                        pts.Add(new PointF(x,Math.Min(line,y)));
                    }
                    pts.Add(new PointF(w,line+1));
                    using(var brush=new SolidBrush(Style.C(new[]{"53508F","393C72","222747"}[layer])))g.FillPolygon(brush,pts.ToArray());
                }
                using(var water=new LinearGradientBrush(new Rectangle(0,line,w,h-line),Style.C("536DA3"),Style.C("141932"),90f))g.FillRectangle(water,0,line,w,h-line);
                for(int i=0;i<170;i++){
                    int y=rng.Next(line,h),dx=(int)((rng.NextDouble()-.5)*(32+(y-line)*2));
                    using(var brush=new SolidBrush(Color.FromArgb(rng.Next(14,85),i%3==0?Color.White:accent)))g.FillRectangle(brush,i%2==0?cx+dx:rng.Next(w),y,rng.Next(2,18),1);
                }
                using(var brush=new SolidBrush(Style.C("10162D"))){
                    for(int i=0;i<115;i++){
                        int x=rng.Next(w);float factor=Math.Min(1,Math.Max(0,(Math.Abs(x-cx)-w*.095f)/(w*.14f)));
                        if(factor>0)Pine(g,brush,x,line+3,h*factor*(float)(.07+.32*rng.NextDouble()));
                    }
                    for(int side=0;side<2;side++) {
                        int edge=side==0?cx-(int)(w*.11f):cx+(int)(w*.104f),end=side==0?0:w;
                        g.FillPolygon(brush,new[]{new Point(edge,line+2),new Point(end,h+28),new Point(end,line-7)});
                    }
                }
                using(var brush=new SolidBrush(Style.C("090E21"))){
                    Pine(g,brush,w-19,h+1,h*.73f);Pine(g,brush,w-39,h+1,h*.47f);Pine(g,brush,w-3,h+2,h*.57f);
                    Pine(g,brush,cx-w*.19f,h+3,h*.53f);Pine(g,brush,cx-w*.23f,h+3,h*.66f);
                }
                using(var shadow=new LinearGradientBrush(ClientRectangle,Style.Bg,Color.Transparent,0f)){
                    var navy=Style.C("10142C");shadow.InterpolationColors=new ColorBlend{Positions=new[]{0f,.28f,.53f,.7f,1f},Colors=new[]{Style.C("151F40"),Color.FromArgb(245,navy),Color.FromArgb(174,navy),Color.FromArgb(16,navy),Color.Transparent}};
                    g.FillRectangle(shadow,ClientRectangle);
                }
            }
        }
        void Weather(Graphics g,double t){
            int w=Width,h=Height;
            for(int i=0;i<13;i++){
                int x=(int)(w*(.47+.51*((i*37)%89)/89)),y=9+(i*43)%(int)(h*.46);
                float size=(float)(2.6+1.6*Math.Sin(t*1.8+i*5));
                Style.Star(g,x,y,size,Color.FromArgb(190,Color.White));
            }
            double fly=(t+1.15)%(Subject=="STARFALL"?2.3:9);
            if(fly<2.25){
                float x=w*.76f-(float)fly*w*.115f,y=-7+(float)fly*36;
                using(var b=new LinearGradientBrush(new PointF(x,y),new PointF(x+53,y-22),Color.White,Color.Transparent))
                using(var p=new Pen(b,1.25f))g.DrawLine(p,x,y,x+53,y-22);
                Style.Star(g,x,y,3,Color.White);
            }
            using(var l=new SolidBrush(Color.FromArgb(138,accent)))for(int i=0;i<10;i++){
                int y=(int)(h*.77)+i*3;
                g.FillRectangle(l,cx+(float)Math.Sin(t*1.24+i*2.32)*(6+i*1.5f)-6,y,2+(float)(6+5*Math.Sin(t*2.1+i*5)),1);
            }
            bool wet=Subject=="RAINY",snow=Subject=="SNOWY",wind=Subject=="WINDY";
            using(var p=new Pen(Color.FromArgb(wet?100:155,Color.White),1.1f))
            using(var b=new SolidBrush(Color.FromArgb(170,accent)))
            for(int i=0;i<(wet?60:snow?40:16);i++){
                float x=(float)(w*.52+((i*73+i*i*17+t*(wind?74:5))%(w*.48)));
                float y=(float)((i*47+i*i*19+t*(wet?154:snow?21:7))%h);
                if(wet)g.DrawLine(p,x-y*.3f,y,x-y*.3f+3,y-10);
                else if(wind)g.DrawLine(p,x,y,x+8+i%12,y-2);
                else {if(!snow)y=h-y;float d=snow?2+i%3:2;g.FillEllipse(b,x+(float)Math.Sin(t+i)*4,y,d,d);}
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            if(Width<20||Height<20)return;

            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Style.Bg);
            var save=g.Save();using(var clip=new GraphicsPath()){
                int d=26;clip.AddArc(0,0,d,d,180,90);clip.AddArc(Width-d,0,d,d,270,90);clip.AddArc(Width-d,Height-d,d,d,0,90);clip.AddArc(0,Height-d,d,d,90,90);clip.CloseFigure();g.SetClip(clip);
                PaintSky(g);
                bool dark=Subject=="NULL";
                var highlight=dark?Color.White:Style.Mint;
                var lettering=dark?Color.White:Style.Text;
                if(Radar.Concert(Subject)||Radar.Rare(Subject)||Subject=="JESTER"||Subject=="RIN"){
                    using(var shade=new LinearGradientBrush(ClientRectangle,Color.Black,Color.Transparent,0f)){
                        float fade=Subject.Length>12?.62f:Subject.Length>7?.59f:.48f;
                        shade.InterpolationColors=new ColorBlend{Positions=new[]{0f,fade-.03f,fade+.14f,1f},Colors=new[]{Tint(Color.Black,38),Tint(Color.Black,Subject=="NULL"?70:147),Tint(Color.Black,0),Tint(Color.Black,0)}};
                        g.FillRectangle(shade,ClientRectangle);
                    }
                }
                int x=20,mid=Height/2;
                
                float max=Width*(Radar.Concert(Subject)?.53f:Radar.Rare(Subject)?.58f:.64f);
                if(!Archive&&Subject.Length>10&&!Radar.Rare(Subject))using(var shade=new LinearGradientBrush(new Rectangle(0,0,Width,Height),Color.FromArgb(130,Style.Bg),Color.FromArgb(90,Style.Bg),0f))g.FillRectangle(shade,0,0,Width,Height);
                Style.Write(g,Kicker,small,highlight,new Rectangle(x,mid-52,Width-35,22));
                Style.Display(g,Subject,x-1,mid-(Subject.Length>12?13:Subject.Length>=10?16:19),Archive?26:Subject.Length>12?22:Subject.Length>=10?31:Math.Min(36,Height*.275f),max,lettering);
                if(Clock!=""){
                    int k=Clock.Length*8+11;
                    Style.Write(g,Clock,clockFont,highlight,new Rectangle(x,mid+21,k,23));x+=k;
                }
                Style.Write(g,Caption,body,lettering,new Rectangle(x,mid+21,Width-x-10,23));
                if(Fraction>=0){
                    using(var b=new SolidBrush(Color.FromArgb(95,lettering)))g.FillRectangle(b,20,Height-10,Width-40,3);
                    using(var b=new SolidBrush(accent))g.FillRectangle(b,20,Height-10,(Width-40)*Math.Min(1,Fraction),3);
                }
            }g.Restore(save);
            Style.Box(g,new RectangleF(.5f,.5f,Width-1.5f,Height-1.5f),13,Color.Transparent,Subject=="NULL"?Color.DimGray:Style.C("3A496D"));
        }
    }
}
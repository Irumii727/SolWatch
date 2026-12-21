using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace SolWatch {
    sealed partial class Scene {
        Bitmap lastSky;
        double began;
        internal bool Fading {get{return lastSky!=null;}}
        readonly Font code=Style.Mono(11);
        readonly Font whisper=new Font("Georgia",17,FontStyle.Italic,GraphicsUnit.Pixel);
        static readonly string[] voidLines={
            "Nothing remains.", "Light ends here.", "The dark has no edge.",
            "All things fade.", "There is no horizon.", "Only the void.",
            "Silence falls inward.", "Even shadows vanish.", "Beyond the last star.",
            "The hollow between.", "Black without end.", "Nothing answers."
        };
        static float Sin(double a){return (float)Math.Sin(a);}
        static float Cos(double a){return (float)Math.Cos(a);}
        static float Unit(double a){return (float)(a-Math.Floor(a));}
        static float Clamp(float n){return Math.Min(1,Math.Max(0,n));}
        static Color Tint(Color c,int a){return Color.FromArgb(Math.Max(0,Math.Min(255,a)),c);}
        static void Glow(Graphics g,float x,float y,float r,Color c){
            using(var path=new GraphicsPath()){
                path.AddEllipse(x-r,y-r,r*2,r*2);
                using(var brush=new PathGradientBrush(path)){
                    brush.CenterColor=c;brush.SurroundColors=new[]{Tint(c,0)};g.FillPath(brush,path);
                }
            }
        }
        void EndFade(){
            if(lastSky!=null){lastSky.Dispose();lastSky=null;}
        }
        void SkyFrame(Graphics g,double t){
            g.DrawImageUnscaled(backdrop,0,0);
            if(!Radar.Concert(cached)&&!Radar.Rare(cached)&&cached!="RIN"&&cached!="JESTER"){Weather(g,t);return;}
            var before=g.Save();
            g.ScaleTransform(Width/514f,Height/140f);
            if(Radar.Concert(cached))ConcertStage(g,t);
            else switch(cached){
                case "NULL":Void(g,t);break;
                case "GLITCHED":Fracture(g,t);break;
                case "CYBERSPACE":Grid(g,t);break;
                case "SINGULARITY":Vortex(g,t);break;
                case "DREAMSPACE":Aurora(g,t);break;
                case "THE RADIANT FOREST":Forest(g,t);break;
                case "RIN":case "JESTER":MerchantArt(g,t,cached=="RIN");break;
            }
            g.Restore(before);
        }
        void PaintSky(Graphics g){
            double now=Freeze??watch.Elapsed.TotalSeconds;
            bool moving=Style.Motion&&Running;
            if(!moving)EndFade();
            if(backdrop==null||cached!=Subject||backdrop.Size!=Size){
                EndFade();
                if(moving&&backdrop!=null&&backdrop.Size==Size&&cached!=Subject&&cached!="WAITING"){
                    lastSky=new Bitmap(Width,Height);
                    using(var old=Graphics.FromImage(lastSky)){
                        old.SmoothingMode=SmoothingMode.AntiAlias;
                        SkyFrame(old,Math.Max(0,now-began));
                    }
                }
                began=now;Build();
            }
            double elapsed=Math.Max(0,now-began);
            SkyFrame(g,moving?elapsed:1.08);
            if(lastSky==null)return;
            float k=Clamp((float)(elapsed/.72));
            if(k>=1){EndFade();return;}
            using(var attributes=new ImageAttributes()){
                var transform=new ColorMatrix();transform.Matrix33=1-k*k*(3-2*k);
                attributes.SetColorMatrix(transform);
                g.DrawImage(lastSky,ClientRectangle,0,0,Width,Height,GraphicsUnit.Pixel,attributes);
            }
        }
        // A warped contour field around an empty core. All tearing stays inside the artwork.
        void Void(Graphics g,double t){
            const float x=392,y=67;
            var contour=new PointF[129];
            for(int band=0;band<24;band++){
                float f=band/23f, r=43+f*f*102;
                float turn=(float)t*.58f+band*.093f;
                using(var pen=new Pen(Tint(Color.White,(int)((1-f)*(band==1?165:band%4==0?81:35))),band==1?1.4f:.8f)){
                    for(int j=0;j<contour.Length;j++){
                        float a=j*6.283185f/128;
                        float warp=Sin(3*a+turn)*.078f+Cos(5*a-turn*1.5f)*.044f+Sin(a*9+2*turn)*.019f;
                        float d=r*(1+warp);
                        float py=y+d*Sin(a);
                        float tear=4*Sin(py*.18+t*2)+2*Sin(py*.96-t*2.6)+12*Sin(py*.32+t)*((int)(py+t*14)%21==0?1:0);
                        contour[j]=new PointF(x+tear+d*Cos(a)*1.13f,py);
                    }
                    g.DrawLines(pen,contour);
                }
            }
            var keep=g.Save();g.SetClip(new Rectangle(180,0,334,140),CombineMode.Intersect);
            using(var line=new Pen(Color.White)){
                for(int i=0;i<138;i++){
                    float distance=Unit(i*.618-t*.075);
                    float angle=i*2.4f+(float)t*.36f+distance*1.8f;
                    float px=x+Cos(angle)*(55+distance*143),py=y+Sin(angle)*(46+distance*84);
                    line.Color=Tint(Color.White,(int)((1-distance)*(70+55*Sin(i+t*3))));
                    g.DrawLine(line,px,py,px+3+i%8,py);
                }
            }
            using(var ink=new SolidBrush(Color.Black)){
                for(int i=0;i<24;i++){
                    float py=140*Unit(i*.4319+t*.045);
                    g.FillRectangle(ink,248+200*Unit(i*.349+t*.02),py,22+86*Unit(i*.525),1+i%4);
                }
            }
            // Short eclipse captions cut into offset slices on entry, then dissolve.
            double phase=t/2.6;
            int n=(int)(Math.Floor(phase)%voidLines.Length);
            float u=Unit(phase);
            float strength=Clamp(.24f+u*8)*Clamp((1-u)*6);
            float center=374+9*Sin(n*3.42),baseline=66+9*Sin(n*2.2);
            float drift=(1-Clamp(u*5))*14;
            using(var phrase=new GraphicsPath()){
                phrase.AddString(voidLines[n],whisper.FontFamily,(int)FontStyle.Italic,19,PointF.Empty,StringFormat.GenericTypographic);
                var bounds=phrase.GetBounds();
                float width=Math.Min(210,bounds.Width);
                using(var m=new Matrix(bounds,new[]{new PointF(center-width/2,baseline-9),new PointF(center+width/2,baseline-9),new PointF(center-width/2,baseline+9)}))phrase.Transform(m);
                using(var shadow=new Pen(Tint(Color.Black,(int)(220*strength)),4){LineJoin=LineJoin.Round})g.DrawPath(shadow,phrase);
                using(var white=new SolidBrush(Tint(Color.White,(int)(242*strength)))){
                    for(int j=0;j<5;j++){
                        var slice=g.Save();
                        g.SetClip(new RectangleF(226,baseline-10+j*4,290,4),CombineMode.Intersect);
                        g.TranslateTransform(drift*Cos(5*j+3*n),0);g.FillPath(white,phrase);g.Restore(slice);
                    }
                }
            }
            g.Restore(keep);
        }
        void Fracture(Graphics g,double t){
            float jitter=(float)Math.Pow(Math.Max(0,Sin(3.3*t)),6);
            var pink=Style.C("FF397B");var cyan=Style.C("20EDFF");
            for(int i=0;i<46;i++){
                float y=Unit(i*.682+t*.038)*140;
                float x=270+231*Unit(i*.317+t*.04);
                using(var b=new SolidBrush(Tint(i%2==0?pink:cyan,27+i%10*7)))g.FillRectangle(b,x,y,8+(i*37)%67,1+i%4);
            }
            for(int i=0;i<3;i++){
                float shift=(i-1)*(4+jitter*10);
                var s=g.Save();g.TranslateTransform(401+shift,66);
                using(var p=new Pen(i==2?Color.White:i==0?pink:cyan,2.5f)){
                    for(int j=0;j<11;j++){
                        var slice=g.Save();g.SetClip(new RectangleF(-85,-55+j*10,170,10),CombineMode.Intersect);
                        g.TranslateTransform(3*Sin(t*2+j*3)+jitter*13*Cos(j+t*4),0);
                        g.DrawPolygon(p,new[]{new Point(-9,-48),new Point(19,-48),new Point(3,-11),new Point(38,-11),new Point(-21,49),new Point(-5,9),new Point(-35,9)});
                        g.Restore(slice);
                    }
                }g.Restore(s);
            }
            using(var p=new Pen(Color.FromArgb(100,Color.Black)))for(int j=0;j<140;j+=4)g.DrawLine(p,250,j,514,j);
        }
        void Grid(Graphics g,double t){
            g.SetClip(new Rectangle(238,0,276,140),CombineMode.Intersect);
            Color light=Style.C("47ECFF");
            using(var p=new Pen(Tint(light,128),1f)){
                for(int i=-10;i<=10;i++)g.DrawLine(p,399+i*8,82,399+i*50,144);
                for(int j=0;j<9;j++){
                    float u=Unit((j+t*1.7)/9);
                    g.DrawLine(p,248,82+60*u*u,514,82+60*u*u);
                }
            }
            using(var b=new SolidBrush(light)){
                for(int i=0;i<24;i++){
                    float x=255+i*11;
                    for(int j=0;j<6;j++){
                        float y=Unit(i*.739+t*(.32+.027*(i%6)))*146-j*10-10;
                        if(y<0||y>72)continue;
                        b.Color=Tint(light,(i%5==0?245:147)-j*23);
                        g.DrawString((i+j)%2==0?"0":"1",code,b,x,y);
                    }
                }
            }
            var state=g.Save();g.TranslateTransform(395,65);
            var points=new PointF[8];
            for(int i=0;i<8;i++){
                double a=i*Math.PI/2+t*.67;
                points[i]=new PointF(Cos(a)*34,Sin(a)*11+(i<4?-20:20)+Sin(t*1.5)*4);
            }
            using(var p=new Pen(light,2))for(int i=0;i<8;i++){
                g.DrawLine(p,points[i],points[(i+1)%4+i/4*4]);
                if(i<4)g.DrawLine(p,points[i],points[i+4]);
            }
            g.Restore(state);
        }
        void Vortex(Graphics g,double t){
            var state=g.Save();g.TranslateTransform(395,67);g.RotateTransform(-19);
            using(var p=new Pen(Color.White)){
                for(int i=0;i<285;i++){
                    float k=Unit(i*.6180339-t*.082);
                    float r=30+107*k*k;
                    float a=i%4*1.570796f+7*k+(float)t*.44f+.16f*Sin(i*3.34);
                    float d=.03f+.09f*(1-k);
                    p.Color=Tint(i%3==1?Style.Gold:Style.C("FF7136"),(int)(220*(1-k)+20));
                    p.Width=i%6==0?2f:1;
                    float y=Sin(i*2.9)*3;
                    g.DrawLine(p,r*Cos(a),r*.52f*Sin(a)+y,r*Cos(a+d),r*.52f*Sin(a+d)+y);
                }
            }
            using(var b=new SolidBrush(Style.C("080510")))g.FillEllipse(b,-29,-29,58,58);
            using(var p=new Pen(Style.Gold,1.7f))g.DrawEllipse(p,-29,-29,58,58);
            using(var p=new Pen(Color.FromArgb(123,255,129,58),5))g.DrawArc(p,-83,-13,166,26,0,180);
            using(var p=new Pen(Color.LemonChiffon,1.7f))g.DrawArc(p,-83,-13,166,26,0,180);
            g.Restore(state);
        }
        void Aurora(Graphics g,double t){
            for(int j=0;j<3;j++){
                Color c=j==0?Style.C("B05DFF"):j==1?Style.C("79DFFF"):Style.C("ED7DFF");
                var edge=new PointF[95];
                using(var brush=new LinearGradientBrush(new Point(0,-16),new Point(0,86),Tint(c,0),Tint(c,130)))
                using(var pen=new Pen(brush,3)){
                    for(int i=0;i<95;i++){
                        float x=232+i*3.1f;
                        float y=40+14*j+13*Sin(t*.83+i*.13+j*2)+9*Cos(i*.22-t*.67);
                        edge[i]=new PointF(x,y);
                        g.DrawLine(pen,x+11,0,x,y);
                    }
                }
                using(var line=new Pen(Tint(c,116),1.6f))g.DrawLines(line,edge);
            }
            float offset=Sin(t*1.1)*4;
            using(var moon=new GraphicsPath(FillMode.Alternate)){
                moon.AddEllipse(376,32+offset,60,60);
                using(var disk=new Region(moon)){
                    using(var cut=new GraphicsPath()){
                        cut.AddEllipse(391,24+offset,54,54);disk.Exclude(cut);
                    }
                    using(var b=new SolidBrush(Style.C("FFE7FF")))g.FillRegion(b,disk);
                }
            }
            for(int i=0;i<27;i++)Style.Star(g,261+246*Unit(i*.618),15+108*Unit(i*.417),2+1.9f*Sin(i*8+t*1.84),Color.White);
        }
        void Forest(Graphics g,double t){
            for(int i=0;i<44;i++){
                float f=Unit(i*.38197+t*(.034+.006*(i%4)));
                float x=270+242*Unit(i*.7353+i*i*.073)+8*Sin(i+t*.89);
                float y=132-133*f;
                float light=(.62f+.38f*Cos(i+t*2))*Sin(f*Math.PI);
                using(var b=new SolidBrush(Tint(Style.Gold,(int)(light*60))))g.FillEllipse(b,x-5,y-5,10,10);
                using(var b=new SolidBrush(Tint(Color.LemonChiffon,(int)(light*255))))g.FillEllipse(b,x-1.5f,y-1.5f,3,3);
                if(i%4==0)Style.Star(g,x,y,light*6,Style.Gold);
            }
        }
        void MerchantArt(Graphics g,double t,bool rin){
            float dx=rin?0:Sin(t*1.2)*5,dy=4*Sin(2*t);
            var state=g.Save();g.TranslateTransform(395+dx,67+dy);g.RotateTransform(6*Sin(t*1.5));
            if(rin){
                for(int i=0;i<8;i++){
                    var s=g.Save();g.RotateTransform(45*i+(float)(t*8%360));
                    using(var b=new SolidBrush(Tint(accent,115)))g.FillEllipse(b,-9,-43,18,31);
                    using(var p=new Pen(Tint(Color.MistyRose,228)))g.DrawEllipse(p,-9,-43,18,31);
                    g.Restore(s);
                }
                Style.Star(g,0,0,30,Color.LavenderBlush);
            }else{
                foreach(int j in new[]{-1,1,0}){
                    var s=g.Save();g.RotateTransform(j*(26+4*Sin(t*2)));
                    Style.Box(g,new RectangleF(-22,-36,44,68),5,j==0?Style.C("2D1649"):Style.C("1B1034"),j==0?Style.Gold:accent);
                    if(j!=0)using(var b=new SolidBrush(Style.Violet))g.FillPolygon(b,new[]{new Point(0,-24),new Point(11,-5),new Point(0,14),new Point(-11,-5)});
                    else{g.ScaleTransform(2,2);Style.Glyph(g,"JESTER",0,-1,Style.Gold);}
                    g.Restore(s);
                }
            }
            g.Restore(state);
            for(int i=0;i<21;i++){
                float x=271+237*Unit(i*.734+t*.023),y=137*Unit(i*.431+t*.092);
                if(rin){
                    var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform((float)(t*53%360)+i*61);
                    using(var b=new SolidBrush(Tint(i%2==0?Color.MistyRose:accent,180)))g.FillEllipse(b,-2,-5,4,10);
                    g.Restore(s);
                }else Style.Star(g,x,y,2+2*Sin(i+t*2.7),i%2==0?accent:Style.Gold);
            }
        }
        void MakeStage(Graphics g){
            g.Clear(Color.Black);
            if(cached=="NULL")return;
            if(Radar.Concert(cached)){ConcertSky(g);return;}
            Color sky=Style.C("110C26");
            if(cached=="THE RADIANT FOREST")sky=Style.C("092120");
            if(cached=="CYBERSPACE")sky=Style.C("040F22");
            if(cached=="RIN")sky=Style.C("2A0F24");
            if(cached=="SINGULARITY")sky=Style.C("170D17");
            g.Clear(sky);
            var state=g.Save();g.ScaleTransform(Width/514f,Height/140f);
            Glow(g,396,66,142,Tint(accent,105));
            for(int i=0;i<64;i++)Style.Star(g,220+300*Unit(i*.735),142*Unit(i*.378),i%5==0?2:1,Tint(accent,159));
            if(cached=="THE RADIANT FOREST"){
                Glow(g,405,60,91,Color.FromArgb(230,255,211,94));
                using(var sun=new SolidBrush(Color.LemonChiffon))g.FillEllipse(sun,386,38,38,38);
                for(int j=0;j<3;j++)using(var trees=new SolidBrush(Style.C(new[]{"457254","17483D","051D1B"}[j]))){
                    for(int i=0;i<30;i++){
                        float x=200+12*i+j*5;
                        float h=26+24*Unit(i*.432+j*.75)+Math.Abs(x-405)*(.42f+.22f*j);
                        Pine(g,trees,x,134+j*6,Math.Min(108+j*9,h));
                    }
                }
            }
            if(cached=="THE RADIANT FOREST"){
                using(var ground=new SolidBrush(Style.C("051D1B")))g.FillEllipse(ground,189,122,420,46);
            }
            if(cached=="JESTER"||cached=="RIN"){
                using(var rail=new Pen(Tint(accent,140))){
                    g.DrawLine(rail,0,7,514,7);g.DrawLine(rail,0,121,514,121);
                    for(int i=0;i<15;i++)Style.Star(g,16+34*i,7,3,accent);
                }
            }
            g.Restore(state);
        }
    }
    sealed class Gallery:NightForm {
        readonly Scene scene;
        readonly Button[] buttons=new Button[13];
        static readonly string[] names={"NULL","GLITCHED","DREAMSPACE","CYBERSPACE","SINGULARITY","THE RADIANT FOREST","RIN","JESTER","SHOW","ODO","VIVARIUM","MONSTRUO","USSEEWA"};
        public Gallery(Icon icon){
            Icon=icon;Text="SolWatch   /   Scene preview";AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(558,536);BackColor=Style.Bg;StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            Style.Label(this,"Scene preview",20,9,240,34,21,Style.Text,true);
            var silent=Style.Label(this,"SILENT   /   DEMO",290,11,245,34,12,Style.Mint);silent.TextAlign=ContentAlignment.MiddleRight;
            scene=new Scene{Bounds=new Rectangle(22,54,514,140)};
            Controls.Add(scene);
            string[] labels={"NULL","Glitched","Dreamspace","Cyberspace","Singularity","The Radiant Forest","Rin","Jester","Show","Odo","Vivarium","Monstruo","Usseewa"};
            Style.Label(this,"ADO CONCERTS",20,379,500,25,12,Style.Gold,true);
            for(int i=0;i<buttons.Length;i++){
                int n=i;
                buttons[i]=i<8?Style.Button(this,labels[i],22+i%2*262,208+i/2*43,252,37,false):
                    i<11?Style.Button(this,labels[i],22+(i-8)*174,407,166,37,false):Style.Button(this,labels[i],22+(i-11)*262,450,252,37,false);
                buttons[i].Click+=delegate{Choose(n);};
            }
            Style.Label(this,"Preview only. Live alerts and history stay unchanged.",20,492,516,33,13,Style.Muted);
            Resize+=delegate{UpdateMotion();};
            KeyPreview=true;KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();};
            Choose(0);
        }
        public void UpdateMotion(){scene.Caption=Style.Motion?"Animated scene":"Motion is off";scene.Running=WindowState!=FormWindowState.Minimized;scene.Redraw();}
        public void Choose(int n){
            scene.Subject=names[n];scene.Kicker=n>=8?"ADO CONCERT   /   PREVIEW":n<6?"RARE BIOME   /   PREVIEW":"MERCHANT   /   PREVIEW";
            scene.Caption=Style.Motion?"Animated scene":"Motion is off";
            for(int i=0;i<buttons.Length;i++){
                buttons[i].BackColor=i==n?Style.Mint:Style.Card;
                buttons[i].ForeColor=i==n?Style.Bg:Style.For(names[i]);
            }
            UpdateMotion();
        }
    }
}
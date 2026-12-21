using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SolWatch {
    sealed partial class Scene {
        static readonly Bitmap[] concertPictures = new Bitmap[5];
        static readonly bool[] concertPictureChecked = new bool[5];
        bool DrawConcertPicture(Graphics g, int n) {
            if (n < 0 || n >= concertPictures.Length) return false;
            if (!concertPictureChecked[n]) {
                concertPictureChecked[n] = true;
                try {
                    string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Artwork", Radar.Concerts[n] + ".png");
                    using (Image image = Image.FromFile(path)) concertPictures[n] = new Bitmap(image);
                } catch (Exception) { }
            }
            Bitmap picture = concertPictures[n];
            if (picture == null || Width <= 0 || Height <= 0) return false;
            float scale = Math.Max((float)Width / picture.Width, (float)Height / picture.Height);
            float sw = Width / scale, sh = Height / scale;
            g.DrawImage(picture, new Rectangle(0, 0, Width, Height), (picture.Width - sw) / 2f, (picture.Height - sh) / 2f, sw, sh, GraphicsUnit.Pixel);
            using (var shade = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(shade, 0, 0, Width, Height);
            float fit = Math.Min((float)Width / picture.Width, (float)Height / picture.Height);
            int pw = Math.Max(1, (int)(picture.Width * fit)), ph = Math.Max(1, (int)(picture.Height * fit));
                        g.DrawImage(picture, new Rectangle((Width - pw) / 2, (Height - ph) / 2, pw, ph));
            return true;
        }
        // Local instrumental visuals. No audio capture, network or bundled game artwork.
        void ConcertSky(Graphics g){
            int n=Array.IndexOf(Radar.Concerts,cached);
            if (DrawConcertPicture(g, n)) return;
            Color baseColor=Style.C(new[]{"251708","24111D","081C38","20112F","0B1233"}[n]);
            g.Clear(baseColor);
            var state=g.Save();g.ScaleTransform(Width/514f,Height/140f);
            Glow(g,398,61,150,Tint(accent,144));
            Glow(g,461,88,85,Tint(n==4?Color.DodgerBlue:accent,104));
            for(int j=0;j<97;j++){
                float x=203+310*Unit(.331*j*j+.5*j),y=114*Unit(j*.613);
                Style.Star(g,x,y,1+j%3,Tint(accent,100));
            }
            if(n==0||n==2){
                using(var b=new SolidBrush(Tint(baseColor,216))){
                    for(int i=0;i<37;i++){
                        float x=220+9*i;
                        Pine(g,b,x,143,25+Math.Abs(400-x)*.24f+22*Unit(i*.615));
                    }
                }
            }
            g.Restore(state);
        }
        void ConcertStage(Graphics g,double t){
            var state=g.Save();
            int n=Array.IndexOf(Radar.Concerts,cached);
            var other=n==4?Color.DodgerBlue:n==3?Color.Aquamarine:n==2?Color.White:n==1?Color.Gold:Color.LemonChiffon;
            var night=Style.C("0B0C1A");
            float beat=.5f+.5f*Sin(t*(4.1+n*.45));
            g.SetClip(new Rectangle(218,0,296,140),CombineMode.Intersect);
            for(int i=0;i<6;i++){
                float left=290+41*i;
                float x=left+62*Sin(t*1.26+i*2.7);
                using(var glow=new LinearGradientBrush(new Point(0,0),new Point(0,113),Tint((i%2==0)?accent:other,3),Tint((i%2==0)?accent:other,89)))
                    g.FillPolygon(glow,new[]{new PointF(left-2,112),new PointF(x-26,0),new PointF(x+26,0),new PointF(left+2,112)});
            }
            if(n==0){
                for(int i=-1;i<=1;i++){
                    float r=(i==0?36:23)+6*(.5f+.5f*Sin(5*t+i*1.7));
                    float x=396+i*57,y=60+Math.Abs(i)*10;
                    using(var p=new Pen(Tint(accent,56),10))g.DrawEllipse(p,x-r,y-r,2*r,2*r);
                    using(var p=new Pen(accent,2))g.DrawEllipse(p,x-r,y-r,2*r,2*r);
                    using(var p=new Pen(other,1.2f))g.DrawArc(p,x-r+6,y-r+6,r*2-12,r*2-12,(float)(t*86%360)+i*30,242);
                }
                Style.Star(g,396,60,16+9*beat,other);
                for(int i=0;i<22;i++)Style.Star(g,276+235*Unit(i*.712+t*.018),112*Unit(i*.497-t*.07),1+3*Unit(i*.47),accent);
            }
            if(n==1){
                for(int i=0;i<6;i++){
                    var saved=g.Save();
                    int col=i%3;
                    g.TranslateTransform(394+(col-1)*51,40+i/3*37+2*Sin(t*3+i));g.RotateTransform((col-1)*6);
                    Style.Box(g,new RectangleF(-23,-15,46,30),4,night,accent);
                    using(var p=new Pen(i%2==0?other:accent,1.7f)){
                        var pts=new PointF[35];
                        for(int j=0;j<35;j++)pts[j]=new PointF(j-17,Sin(j*.43+i+t*6)*(3+7*beat)*Sin(j*.092));
                        g.DrawLines(p,pts);
                    }
                    g.Restore(saved);
                }
                using(var p=new Pen(other,1.7f)){
                    for(int j=0;j<3;j++)g.DrawLine(p,308,89+j*8,483,89+j*8);
                    foreach(int x in new[]{308,483})g.DrawLine(p,x,84,x,113);
                }
            }
            if(n==2){
                using(var p=new Pen(Tint(other,104),1))g.DrawBezier(p,275,1,333,26,422,36,515,2);
                for(int i=0;i<16;i++){
                    var s=g.Save();float x=281+227*Unit(i*.638);
                    float y=14+92*Unit(i*.71+t*.036);
                    g.TranslateTransform(x,y);g.RotateTransform(16*Sin(t+i));float d=4+5*Unit(i*.64);
                    Style.Box(g,new RectangleF(-d,-d,2*d,2*d),1,Tint(accent,40),Tint(other,120));g.Restore(s);
                }
                for(int i=0;i<14;i++){
                    var s=g.Save();float x=295+i*16;
                    g.TranslateTransform(x,102+8*Sin(i*3));g.RotateTransform(12*Sin(t*2+i));
                    using(var b=new SolidBrush(i%2==0?accent:Tint(other,164))){
                        for(int j=0;j<5;j++){g.RotateTransform(72);g.FillEllipse(b,-2,-8,4,7);}
                    }g.Restore(s);
                }
                var rose=g.Save();g.TranslateTransform(394,62);g.RotateTransform(12*Sin(t*.77));
                for(int j=0;j<9;j++){
                    g.RotateTransform(40);
                    float h=27+5*beat;
                    using(var b=new SolidBrush(Tint(accent,105)))g.FillEllipse(b,-9,-h,18,h);
                    using(var p=new Pen(other,1))g.DrawEllipse(p,-9,-h,18,h);
                }
                Style.Star(g,0,0,13,other);g.Restore(rose);
            }
            if(n==3){
                for(int j=0;j<2;j++){
                    var s=g.Save();g.TranslateTransform(396,17+j*84);g.RotateTransform(j==0?-7:7);
                    using(var b=new SolidBrush(Tint(j==0?other:accent,170)))
                        for(int k=-15;k<15;k++)g.FillRectangle(b,9*k+(j==0?1:-1)*18*Unit(t*.84),9*(k&1)-9,9,9);
                    g.Restore(s);
                }
                var burst=g.Save();g.TranslateTransform(401,60);g.RotateTransform(8*Sin(t*2));
                PointF[] polygon=new PointF[34];
                for(int i=0;i<34;i++){
                    float r=i%2==1?27:39+10*Sin(t*4+i*.7);
                    polygon[i]=new PointF(1.32f*r*Cos(i*Math.PI/17),r*Sin(i*Math.PI/17));
                }
                using(var b=new SolidBrush(night))g.FillPolygon(b,polygon);
                using(var p=new Pen(accent,2))g.DrawPolygon(p,polygon);
                using(var p=new Pen(other,4))g.DrawLines(p,new[]{new Point(-31,-4),new Point(-13,9),new Point(1,-8),new Point(13,9),new Point(29,-5)});
                g.Restore(burst);
            }
            if(n==4){
                var blade=g.Save();g.TranslateTransform(398,59);g.RotateTransform((float)(t*48%360));
                for(int i=0;i<30;i++){
                    g.RotateTransform(12);
                    using(var b=new SolidBrush(i%2==0?accent:other))
                        g.FillPolygon(b,new[]{new PointF(-5,-32),new PointF(8,-48-beat*4),new PointF(4,-33)});
                }
                using(var b=new SolidBrush(night))g.FillEllipse(b,-34,-34,68,68);
                using(var p=new Pen(Color.White,1.5f))g.DrawEllipse(p,-33,-33,66,66);
                g.Restore(blade);
                for(int i=0;i<2;i++){
                    var pts=new PointF[115];
                    for(int j=0;j<115;j++)pts[j]=new PointF(285+2*j,59+Sin(j*.21+t*5+Math.PI*i)*(4+18*Sin(j*.083+t*2)));
                    using(var p=new Pen(i==0?other:accent,2))g.DrawLines(p,pts);
                }
            }
            using(var b=new SolidBrush(Tint(night,214)))g.FillRectangle(b,236,112,278,28);
            using(var b=new SolidBrush(accent)){
                for(int i=0;i<61;i++){
                    float level=4+15*(.5f+.5f*Sin(t*4+i*.46))*(.65f+.35f*Cos(i*1.67+t*3));
                    b.Color=Tint(i%5==0?other:accent,128+i%3*49);
                    g.FillRectangle(b,266+4*i,134-level,2.2f,level);
                }
            }
            g.Restore(state);
        }
    }
}
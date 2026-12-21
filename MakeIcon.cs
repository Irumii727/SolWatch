using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Drawing.Imaging;
namespace SolWatch {
    static class MakeIcon {
        static void Main(){
            using(var fs=new BinaryWriter(File.Create("SolWatch.ico"))){
                int[] sizes={16,24,32,48,64,128,256};
                fs.Write((short)0);fs.Write((short)1);fs.Write((short)sizes.Length);int offset=6+sizes.Length*16;
                var parts=new System.Collections.Generic.List<byte[]>();
                foreach(int size in sizes)using(var b=new Bitmap(size,size))using(var g=Graphics.FromImage(b))using(var mem=new MemoryStream()){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    using(var fill=new SolidBrush(Style.Bg))g.FillEllipse(fill,0,0,size-1,size-1);
                    Style.Halo(g,size/2f,size/2f,size*.46f);
                    b.Save(mem,ImageFormat.Png);
                    var part=mem.ToArray();parts.Add(part);
                    fs.Write((byte)size);fs.Write((byte)size);fs.Write((byte)0);fs.Write((byte)0);
                    fs.Write((short)1);fs.Write((short)32);fs.Write(part.Length);fs.Write(offset);offset+=part.Length;
                }
                foreach(var part in parts)fs.Write(part);
            }
        }
    }
}
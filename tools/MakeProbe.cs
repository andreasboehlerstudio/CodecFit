using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

class StereoProbe
{
    const int W=1280, H=720, Rate=48000;
    static Color White=Color.FromArgb(238,247,252), Mint=Color.FromArgb(68,238,213),
        Pale=Color.FromArgb(170,193,213), Idle=Color.FromArgb(102,131,154), Line=Color.FromArgb(42,65,84);
    static double Sat(double x) { return Math.Min(1,Math.Max(0,x)); }
    static double Att(double x) { return .5-.5*Math.Cos(Sat(x)*Math.PI); }
    static double Pulse(double x) { return Att(x/.053)*Att((.78-x)/.30)*Math.Exp(-Math.Max(0,x)*1.5); }
    static double Tone(double t, double pitch)
    {
        double p=2*Math.PI*t*pitch;
        return Pulse(t)*(.115*Math.Sin(p)+.019*Math.Sin(2*p)+.005*Math.Sin(3*p));
    }
    static void Sound()
    {
        using(var file=new BinaryWriter(File.Create("stereo.pcm")))
        for(int i=0;i<Rate*8;i++)
        {
            double sec=(double)i/Rate, t=sec%2;
            short sample=(short)Math.Round((Tone(t-.125,392)+Tone(t-1.0,493.883))*32767);
            bool left=((int)sec&2)==0;
            file.Write((short)(left?sample:0));
            file.Write((short)(left?0:sample));
        }
    }
    static void Caption(Graphics g, string s, float x, float y, float size, Color color,
                        string family="Segoe UI", StringAlignment align=StringAlignment.Center)
    {
        using(var font=new Font(family,size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(color))
        using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone())
        {
            fmt.Alignment=align;
            fmt.LineAlignment=StringAlignment.Center;
            g.DrawString(s,font,brush,new PointF(x,y),fmt);
        }
    }
    static void Channel(Graphics g, bool active, bool left, double t)
    {
        Color c=active ? Mint : Idle;
        float cx=left?360:920;
        float cy=295;
        double wave=Pulse(t-.125)+Pulse(t-1.0);
        GraphicsState saved=g.Save();
        g.TranslateTransform(cx,cy);
        if(!left) g.ScaleTransform(-1,1);
        using(var brush=new SolidBrush(Color.FromArgb(active ? 23 : 8, c)))
        using(var line=new Pen(c, 5))
        {
            g.FillEllipse(brush,-88,-88,176,176);
            line.LineJoin=LineJoin.Round;
            line.StartCap=line.EndCap=LineCap.Round;
            Point[] cone={new Point(-46,-16),new Point(-28,-16),new Point(-4,-37),
                new Point(-4,37),new Point(-28,16),new Point(-46,16)};
            using(var fill=new SolidBrush(c)) g.FillPolygon(fill,cone);
            g.DrawPolygon(line,cone);
            for(int j=0;j<3;j++)
            {
                float r=18+13*j+(active?(float)wave*7:0);
                line.Color=Color.FromArgb(active ? (int)(147+108*wave) : 88,c);
                line.Width=active?5.5f:4;
                g.DrawArc(line,-r-3,-r,2*r,2*r,-43,86);
            }
        }
        g.Restore(saved);
        Caption(g,left?"Links":"Rechts",cx,442,61,active?White:Idle,"Segoe UI Semibold");
    }
    static void Frame(Graphics g,int n)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        double t=n/25.0;
        bool left=n/50%2==0;
        using(var bg=new LinearGradientBrush(new Rectangle(0,0,W,H),Color.FromArgb(15,35,54),Color.FromArgb(5,17,29),81f))
            g.FillRectangle(bg,0,0,W,H);
        Caption(g,"Stereotest",80,88,45,White,"Segoe UI Semibold",StringAlignment.Near);
        Caption(g,"00:0"+(int)t,1057,92,32,Mint,"Consolas",StringAlignment.Far);
        Caption(g,"/ 00:08",1200,92,32,Pale,"Consolas",StringAlignment.Far);
        using(var pen=new Pen(Line,2))
        {
            g.DrawLine(pen,80,147,1200,147);
            g.DrawLine(pen,640,220,640,477);
        }
        Channel(g,left,true,t%2);
        Channel(g,!left,false,t%2);
        using(var track=new SolidBrush(Line))
        using(var elapsed=new SolidBrush(Mint))
        for(int i=0;i<4;i++)
        {
            float start=80+283*i;
            g.FillRectangle(track,start,548,271,7);
            float s=(float)Sat((n+1-50*i)/50.0);
            if(s>0) g.FillRectangle(elapsed,start,548,271*s,7);
        }
        Caption(g,"Der Ton wechselt alle zwei Sekunden die Seite.",640,620,30,Pale);
    }
    static void Check()
    {
        using(var audio=new BinaryReader(File.OpenRead("decoded.pcm")))
        for(int idx=0;idx<4;idx++)
        {
            double a=0,b=0;
            int count=0;
            for(int n=0;n<Rate*2 && audio.BaseStream.Position+4<=audio.BaseStream.Length;n++)
            {
                double l=audio.ReadInt16()/32768.0,r=audio.ReadInt16()/32768.0;
                a+=l*l;
                b+=r*r;
                count++;
            }
            Console.WriteLine("{0}-{1}s {2} samples | L {3:f1} dB | R {4:f1} dB",2*idx,2*idx+2,count,10*Math.Log10(a/count),10*Math.Log10(b/count));
            if(count<Rate*1.98 || ((idx%2==0)?a:b)<0.001*count || ((idx%2==0)?b:a)>1e-8*count) throw new Exception("Abweichende Kanalpegel");
        }
    }
    static void Main(string[] args)
    {
        if(args.Length>0){ Check(); return; }
        Sound();
        var ps=new ProcessStartInfo("ffmpeg.exe",
          "-hide_banner -loglevel warning -y -f rawvideo -video_size 1280x720 -pix_fmt bgra -r 25 -i pipe:0 -f s16le -ar 48000 -ac 2 -i stereo.pcm "+
          "-map 0:v:0 -map 1:a:0 -vf scale=out_color_matrix=bt709:out_range=tv,format=yuv420p -c:v libx264 -preset fast -crf 15 -level:v 4.1 -profile:v high -g 50 -colorspace bt709 -color_trc bt709 -color_primaries bt709 -c:a ac3 -b:a 224k -metadata:s:a:0 language=deu Abspieltest.mkv");
        ps.UseShellExecute=false;
        ps.CreateNoWindow=true;
        ps.RedirectStandardInput=true;
        using(var process=Process.Start(ps))
        using(var image=new Bitmap(W,H,PixelFormat.Format32bppArgb))
        {
            var raw=new byte[W*H*4];
            var rect=new Rectangle(0,0,W,H);
            using(var stdin=process.StandardInput.BaseStream)
            for(int i=0;i<200;i++)
            {
                using(var graphics=Graphics.FromImage(image)) Frame(graphics,i);
                BitmapData locked=image.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                Marshal.Copy(locked.Scan0,raw,0,raw.Length);
                image.UnlockBits(locked);
                stdin.Write(raw,0,raw.Length);
            }
            process.WaitForExit();
            if(process.ExitCode!=0) throw new Exception("FFmpeg-Fehler");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("CodecFit")]
[assembly: AssemblyDescription("Videoprüfung und Export für Infuse Free. Gecodet von Andreas Böhler.")]
[assembly: AssemblyCompany("Andreas Böhler")]
[assembly: AssemblyProduct("CodecFit")]
[assembly: AssemblyCopyright("© 2026 Andreas Böhler")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace CodecFit
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ExportWindow(args));
        }
    }

    internal static class Theme
    {
        public static Color Hex(int rgb) { return Color.FromArgb(unchecked((int)0xff000000)|rgb); }
        public static readonly Color Page=Hex(0x101014), Panel=Hex(0x1e1e25), Light=Hex(0x303039),
            Ink=Hex(0xf6f6fb), Dim=Hex(0xb4b5c3), Faint=Hex(0x90909e), Cyan=Hex(0x30bafa),
            Line=Hex(0x32323c), Gold=Hex(0xffcd6b), Green=Hex(0x77debd), Pink=Hex(0xff879a);
        static readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        public static Font FontAt(float size,bool bold) {
            int px=Math.Max(9,(int)Math.Round(size)), key=bold?-px:px;
            if(!fonts.ContainsKey(key)) fonts[key]=new Font(bold?"Segoe UI Semibold":"Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel);
            return fonts[key];
        }
        public static void Text(Graphics g,string value,Rectangle bounds,float size,Color color,bool bold=false,
                                TextFormatFlags flags=TextFormatFlags.Left) {
            if(bounds.Width<=1 || bounds.Height<=1) return;
            TextRenderer.DrawText(g,value??"",FontAt(size,bold),bounds,color,flags|TextFormatFlags.NoPadding|
                TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
        public static GraphicsPath Round(Rectangle rect,int radius) {
            var p=new GraphicsPath();
            int d=Math.Max(1,Math.Min(2*radius,Math.Min(rect.Width,rect.Height)));
            p.AddArc(rect.X,rect.Y,d,d,180,90); p.AddArc(rect.Right-d,rect.Y,d,d,270,90);
            p.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90); p.AddArc(rect.X,rect.Bottom-d,d,d,90,90);
            p.CloseFigure(); return p;
        }
        public static void Fill(Graphics g,Rectangle bounds,int r,Color fill,Color? stroke=null) {
            if(bounds.Height<2 || bounds.Width<2) return;
            bounds.Width--;bounds.Height--;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Round(bounds,r))
            using(var brush=new SolidBrush(fill)){
                g.FillPath(brush,path);
                if(stroke.HasValue) using(var pen=new Pen(stroke.Value))g.DrawPath(pen,path);
            }
        }
        public static void Rule(Graphics g,int x,int y,int w) {
            using(var pen=new Pen(Line))g.DrawLine(pen,x,y,x+w,y);
        }
        public static void Symbol(Graphics g,string key,int x,int y,int size,Color c) {
            if(String.IsNullOrEmpty(key))return;
            var saved=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(x,y);g.ScaleTransform(size/24f,size/24f);
            using(var p=new Pen(c,1.65f)) {
                p.StartCap=LineCap.Round; p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(key) {
                    case "home": g.DrawLines(p,new[]{new Point(3,10),new Point(12,3),new Point(21,10),new Point(21,21),new Point(15,21),new Point(15,14),new Point(9,14),new Point(9,21),new Point(3,21),new Point(3,10)}); break;
                    case "tv": using(var path=Round(new Rectangle(2,4,20,13),2))g.DrawPath(p,path);
                        g.DrawLine(p,12,17,12,21);g.DrawLine(p,7,21,17,21);break;
                    case "play": g.DrawPolygon(p,new[]{new Point(6,3),new Point(20,12),new Point(6,21)});break;
                    case "plus":g.DrawLine(p,12,4,12,20);g.DrawLine(p,4,12,20,12);break;
                    case "dot":using(var b=new SolidBrush(c))g.FillEllipse(b,7,7,10,10);break;
                    case "info":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,11,12,16);g.DrawLine(p,12,7,12,7.6f);break;
                    case "help":g.DrawEllipse(p,2,2,20,20);g.DrawArc(p,9,6,6,6,180,270);g.DrawLine(p,12,12,12,13);g.DrawLine(p,12,17,12,17.4f);break;
                    case "clock":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,6,12,12);g.DrawLine(p,12,12,16,14);break;
                    case "reload":g.DrawArc(p,3,3,18,18,46,282);g.DrawLine(p,20,3,20,8);g.DrawLine(p,15,8,20,8);break;
                    case "bin":g.DrawLine(p,3,6,21,6);g.DrawLine(p,9,3,15,3);g.DrawLines(p,new[]{new Point(5,6),new Point(6,21),new Point(18,21),new Point(19,6)});
                        g.DrawLine(p,10,10,10,17);g.DrawLine(p,14,10,14,17);break;
                    case "folder":g.DrawPolygon(p,new[]{new Point(2,5),new Point(9,5),new Point(12,8),new Point(22,8),new Point(22,20),new Point(2,20)});break;
                    case "coffee":g.DrawArc(p,15,8,7,7,-90,180);g.DrawLines(p,new[]{new Point(3,8),new Point(17,8),new Point(17,13)});
                        g.DrawLine(p,3,8,3,13);g.DrawArc(p,3,8,14,10,0,180);g.DrawLine(p,2,21,19,21);
                        g.DrawLine(p,8,2,8,5);g.DrawLine(p,12,2,12,5);break;
                    case "check":g.DrawLines(p,new[]{new Point(4,12),new Point(9,17),new Point(20,6)});break;
                    case "audio":for(int i=0;i<5;i++){int a=new[]{3,7,10,5,3}[i];g.DrawLine(p,4+4*i,12-a,4+4*i,12+a);}break;
                    case "stop":g.DrawRectangle(p,5,5,14,14);break;
                    case "list":for(int i=5;i<=19;i+=7) {g.DrawLine(p,3,i,4,i);g.DrawLine(p,8,i,21,i);} break;
                    case "file":DrawFilm(g,p);break;
                    case "sub":g.DrawRectangle(p,2,5,20,14);g.DrawLine(p,5,12,10,12);g.DrawLine(p,13,12,19,12);g.DrawLine(p,7,15,17,15);break;
                }
            }
            g.Restore(saved);
        }
        static void DrawFilm(Graphics g, Pen p) {
            g.DrawRectangle(p,3,3,18,18);g.DrawLine(p,7,3,7,21);g.DrawLine(p,17,3,17,21);
            for(int i=9;i<=15;i+=6) {g.DrawLine(p,3,i,7,i);g.DrawLine(p,17,i,21,i);}
        }
    }

    internal sealed class Mark : Control
    {
        public static void Draw(Graphics g,float width) {
            var s=g.Save(); g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(width/48f,width/48f);
            using(var b=new LinearGradientBrush(new Point(5,4),new Point(41,42),Theme.Hex(0x7ae2ff),Theme.Hex(0x169ded))) {
                g.FillPolygon(b,new[]{new Point(5,4),new Point(29,17),new Point(21,22),new Point(13,17),new Point(13,32),
                    new Point(35,19),new Point(44,24),new Point(5,45)});
            }
            using(var pen=new Pen(Theme.Hex(0xff8097),5f)) {pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,25,5,42,15);}
            g.Restore(s);
        }
    }

    internal sealed class Sheet : Panel
    {
        public Action<Graphics> Painter;
        public bool ResizeRail;
        public Sheet() {DoubleBuffered=true;ResizeRedraw=true;BackColor=Theme.Page;}
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x84 && ResizeRail && IsHandleCreated) {
                var pt=PointToClient(new Point(unchecked((short)(long)m.LParam),unchecked((short)((long)m.LParam>>16))));
                if(pt.X<6 || pt.Y>Height-7) {m.Result=(IntPtr)(-1);return;}
            }
            base.WndProc(ref m);
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            base.OnPaintBackground(e);
            if(Painter!=null && Width>1 && Height>1)Painter(e.Graphics);
        }
    }

    internal sealed class Key : Button
    {
        public string Glyph,Look;
        public float S=1;
        public bool Active;
        bool hover;
        public Key() {
            SetStyle(ControlStyles.SupportsTransparentBackColor|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
            BackColor=Color.Transparent;Cursor=Cursors.Hand;UseMnemonic=false;
        }
        protected override void OnMouseEnter(EventArgs e) {hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e) {hover=false;Invalidate();base.OnMouseLeave(e);}
        int P(float v){return (int)Math.Round(v*S);}
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;bool over=Enabled && hover;
            var fill=over?Theme.Hex(0x464650):Theme.Light;var fg=Theme.Ink; Color? line=null;
            bool nav=Look=="nav"||Look=="gold";
            if(nav) {fill=Active?Theme.Hex(0x2d2d38):over?Theme.Hex(0x262630):Color.Transparent;fg=Active?Theme.Ink:Theme.Hex(0xdcdce7);}
            if(Look=="gold"){fill=over?Theme.Hex(0x493423):Theme.Hex(0x31261e);fg=Theme.Gold;line=Theme.Hex(0x5c4326);}
            if(Look=="main"){fill=over?Theme.Hex(0x68ceff):Theme.Cyan;fg=Theme.Hex(0x081424);}
            if(Look=="stop"){fill=Theme.Hex(0xa4394e);fg=Theme.Ink;}
            if(Look=="link"){fill=over?Theme.Light:Color.Transparent;fg=over?Theme.Ink:Theme.Dim;}
            if(!Enabled){fill=nav || Look=="link"?Color.Transparent:Theme.Hex(0x26262e);fg=Theme.Hex(0x858591);}
            Theme.Fill(g,ClientRectangle,P(7),fill,line);
            if(Active && Look=="nav") {
                if(Glyph=="home")Theme.Fill(g,new Rectangle(0,P(9),P(4),Height-P(18)),P(2),Theme.Cyan);
                else Theme.Symbol(g,"check",Width-P(27),(Height-P(15))/2,P(15),Theme.Cyan);
            }
            float fs=(Look=="link"?12.5f:13.5f)*S;
            var font=Theme.FontAt(fs,true);
            int icon=Glyph==null?0:P(17),gap=icon==0 || String.IsNullOrEmpty(Text)?0:P(9);
            int len=TextRenderer.MeasureText(g,Text,font,new Size(2000,300),TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
            int x=nav?P(12):Math.Max(P(5),(Width-len-icon-gap)/2);
            if(icon>0)Theme.Symbol(g,Glyph,x,(Height-icon)/2,icon,Active?Theme.Cyan:fg);
            if(!String.IsNullOrEmpty(Text))Theme.Text(g,Text,new Rectangle(x+icon+gap,0,Width-x-icon-gap-P(3),Height),fs,fg,true);
            if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-3,-3),fg,Theme.Page);
        }
    }
    internal sealed class Meter : Control {
        int value;
        public int Value { set{this.value=value;Invalidate();} }
        public Meter(){DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.Clear(Theme.Line);
            using(var b=new SolidBrush(Theme.Cyan)) e.Graphics.FillRectangle(b,0,0,(int)(Width*value/100.0),Height);
        }
    }

    // Custom title area with standard window commands and edge hit-testing.
    internal class DarkWindow : Form
    {
        const int WmNcHitTest=0x84, HtCaption=2, WmNcDoubleClick=0xA3;
        readonly CaptionKey closeKey,minKey,maxKey;
        float barScale=1;
        public string Caption="";
        public int BarHeight { get {return Math.Max(1,(int)Math.Round(36*barScale));} }
        public bool Resizable=true;
        static int Lo(IntPtr p) {return unchecked((short)((long)p & 0xffff));}
        static int Hi(IntPtr p) {return unchecked((short)(((long)p >> 16) & 0xffff));}
        public DarkWindow() {
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Theme.Page;ForeColor=Theme.Ink;DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw,true);
            minKey=NewCaptionKey(0,"Minimieren",delegate {WindowState=FormWindowState.Minimized;});
            maxKey=NewCaptionKey(1,"Maximieren",delegate {ToggleSize();});
            closeKey=NewCaptionKey(2,"Schließen",delegate {Close();});
            LayoutCaption(1);
        }
        CaptionKey NewCaptionKey(int mode,string name,EventHandler click) {
            var key=new CaptionKey {Mode=mode,AccessibleName=name,TabStop=false};
            key.Click+=click;Controls.Add(key);return key;
        }
        protected void ToggleSize(){
            if(!Resizable)return;
            if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
            else {
                var sc=Screen.FromControl(this);
                var a=sc.WorkingArea;
                MaximizedBounds=new Rectangle(a.X-sc.Bounds.X,a.Y-sc.Bounds.Y,a.Width,a.Height);
                WindowState=FormWindowState.Maximized;
            }
        }
        public void LayoutCaption(float s) {
            if(closeKey==null)return;
            barScale=s;int w=(int)Math.Round(46*s), h=BarHeight;
            minKey.Visible=maxKey.Visible=Resizable;
            closeKey.SetBounds(ClientSize.Width-w,0,w,h-1);
            maxKey.SetBounds(ClientSize.Width-w*2,0,w,h-1);
            minKey.SetBounds(ClientSize.Width-w*3,0,w,h-1);
            maxKey.Mode=WindowState==FormWindowState.Maximized ? 3:1;
            maxKey.AccessibleName=maxKey.Mode==3?"Wiederherstellen":"Maximieren";
            maxKey.Invalidate();
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            base.OnPaintBackground(e);
            int h=BarHeight,w=ClientSize.Width;
            using(var bg=new SolidBrush(Theme.Hex(0x141419)))e.Graphics.FillRectangle(bg,0,0,w,h);
            Theme.Rule(e.Graphics,0,h-1,w);
            string title=String.IsNullOrEmpty(Caption)?Text:Caption;
            int edge=Resizable?(int)(142*barScale):(int)(49*barScale);
            Theme.Text(e.Graphics,title,new Rectangle(edge,0,w-edge*2,h-1),13*barScale,Theme.Ink,true,TextFormatFlags.HorizontalCenter);
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==WmNcHitTest && IsHandleCreated) {
                var pt=PointToClient(new Point(Lo(m.LParam),Hi(m.LParam)));
                if(closeKey!=null && pt.Y>=0 && pt.Y<BarHeight &&
                    (closeKey.Bounds.Contains(pt) || (Resizable && (maxKey.Bounds.Contains(pt) || minKey.Bounds.Contains(pt))))) {
                    m.Result=(IntPtr)1;return;
                }
                int edge=Math.Max(4,(int)(6*barScale));
                if(Resizable && WindowState==FormWindowState.Normal) {
                    bool l=pt.X<edge,r=pt.X>=ClientSize.Width-edge,t=pt.Y<edge,b=pt.Y>=ClientSize.Height-edge;
                    int result=t?(l?13:r?14:12):b?(l?16:r?17:15):l?10:r?11:0;
                    if(result!=0){m.Result=(IntPtr)result;return;}
                }
                if(pt.Y<BarHeight){m.Result=(IntPtr)HtCaption;return;}
            }
            if(m.Msg==WmNcDoubleClick && (int)m.WParam==HtCaption) {ToggleSize();m.Result=IntPtr.Zero;return;}
            base.WndProc(ref m);
        }
        sealed class CaptionKey : Button {
            public int Mode;
            bool hover;
            public CaptionKey() {FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Theme.Hex(0x141419);DoubleBuffered=true;}
            protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
            protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.Clear(hover?(Mode==2?Theme.Hex(0xc42b3b):Theme.Light):BackColor);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                int x=Width/2,y=Height/2,d=Math.Max(4,(int)Math.Round(Height/7f));
                using(var p=new Pen(hover?Color.White:Theme.Dim,Math.Max(1,Height/32f))){
                    if(Mode==0)g.DrawLine(p,x-d,y,x+d,y);
                    if(Mode==1)g.DrawRectangle(p,x-d,y-d,2*d,2*d);
                    if(Mode==2){g.DrawLine(p,x-d,y-d,x+d,y+d);g.DrawLine(p,x-d,y+d,x+d,y-d);}
                    if(Mode==3){g.DrawRectangle(p,x-d,y-d/2,d+d/2,d+d/2);g.DrawLines(p,new[]{
                        new Point(x-d/2,y-d/2),new Point(x-d/2,y-d),new Point(x+d,y-d),new Point(x+d,y+d/2),new Point(x+d/2,y+d/2)});}
                }
            }
        }
    }

    internal class ExportWindow : DarkWindow
    {
        internal const string CoffeeUrl="https://paypal.me/andyboehler";
        static readonly Color Ink=Theme.Ink, Dim=Theme.Dim, Mint=Theme.Green;
        readonly Sheet rail=new Sheet(), hero=new Sheet(), details=new Sheet(), output=new Sheet(), tray=new Sheet();
        readonly Key[] profiles=new Key[4];
        readonly Key home,help,about,coffee,add,sample,start,scan,clear,open,target,reset,show;
        readonly ListView queue=new ListView();
        readonly Meter meter=new Meter();
        readonly Label info=new Label();
        readonly ToolTip hint=new ToolTip();
        readonly string tools;
        readonly Bitmap art;
        readonly ImageList rowSize=new ImageList();
        string destination,lastFolder;
        int selectedProfile;
        CancellationTokenSource job;
        bool closeWhenStopped,ready;
        float scale=1,screenDpi=1;
        class Entry {
            public string Source,Output,Error;
            public Plan Plan;
            public bool Completed;
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int sz);
        static void DarkBar(Form window) {
            try { int mode=1;DwmSetWindowAttribute(window.Handle,20,ref mode,4); }
            catch(DllNotFoundException){} catch(EntryPointNotFoundException){}
        }
        static Key ButtonAt(Control parent,string label,string symbol,string style,EventHandler click) {
            var key=new Key {Text=label,Glyph=symbol,Look=style,AccessibleName=label};
            key.Click+=click;
            parent.Controls.Add(key);
            return key;
        }
        int P(float v) {return (int)Math.Round(scale*v);}
        void At(Control c,int x,int y,int w,int h) {
            var key=c as Key;
            if(key!=null)key.S=scale;
            c.SetBounds(x,y,w,h);
        }
        static void PutMark(Graphics g,int x,int y,int size) {
            var t=g.Save(); g.TranslateTransform(x,y);Mark.Draw(g,size);g.Restore(t);
        }
        void T(Graphics g,string label,int x,int y,int w,int h,float font,Color c,bool bold=false,TextFormatFlags flags=TextFormatFlags.Left) {
            Theme.Text(g,label,new Rectangle(x,y,w,h),font*scale,c,bold,flags);
        }

        public ExportWindow(string[] args)
        {
            SuspendLayout();
            Text="CodecFit  ·  Infuse Free für Apple TV";Caption="CodecFit   ·   Übersicht";BackColor=Theme.Page;ForeColor=Ink;
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=true;
            using(var g=Graphics.FromHwnd(IntPtr.Zero))screenDpi=g.DpiX/96f;
            var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize=new Size(Math.Min((int)(1250*screenDpi),screen.Width-42),Math.Min((int)(791*screenDpi),screen.Height-40));
            MinimumSize=new Size(Math.Min((int)(964*screenDpi),screen.Width-42),Math.Min((int)(628*screenDpi),screen.Height-36));
            try {Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);} catch {}
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("CodecFit.Cinema.jpg"))
            using(var src=Image.FromStream(s)) art=new Bitmap(src);
            tools=Converter.FindTools();
            Controls.AddRange(new Control[]{rail,hero,details,output,tray,info,meter});
            rail.ResizeRail=true;rail.Painter=RailPaint;hero.Painter=HeroPaint;details.Painter=DetailPaint;
            output.Painter=OutputPaint;tray.Painter=TrayPaint;

            home=ButtonAt(rail,"Übersicht","home","nav",delegate {
                if(queue.Items.Count==0) {if(add.Enabled) add.Focus();}
                else {queue.Items[0].EnsureVisible();queue.Items[0].Selected=true;queue.Focus();}
            });
            home.Active=true;
            string[] labels={"Apple TV 4K","Apple TV HD","MKV · Stereo","MP4 · Full HD"};
            for(int i=0;i<4;i++) {
                int k=i;
                profiles[i]=ButtonAt(rail,labels[i],i<2?"tv":"file","nav",delegate{
                    if(job!=null || selectedProfile==k)return;
                    selectedProfile=k;Sync();StartCheck();
                });
            }
            help=ButtonAt(rail,"Hilfe","help","nav",ShowHelpText);
            about=ButtonAt(rail,"Über CodecFit","info","nav",ShowAbout);
            coffee=ButtonAt(rail,"Buy me a coffee","coffee","gold",OpenCoffee);
            hint.SetToolTip(coffee,"Freiwillig über PayPal.Me unterstützen\n"+CoffeeUrl);
            add=ButtonAt(hero,"Videos wählen","plus","main",Choose);
            sample=ButtonAt(hero,"30 s testen","clock","soft",delegate {BeginExport(true);});
            start=ButtonAt(hero,"Anpassen","play","soft",delegate {if(job!=null)RequestStop();else BeginExport(false);});
            hint.SetToolTip(sample,"Erstellt einen Ausschnitt aus dem markierten oder ersten geprüften Video.");
            scan=ButtonAt(tray,"Neu prüfen","reload","link",delegate { StartCheck(); });
            clear=ButtonAt(tray,"Liste leeren","bin","link",delegate {queue.Items.Clear(); Sync();});
            open=ButtonAt(output,"Öffnen","folder","soft",delegate {Reveal(lastFolder);});
            target=ButtonAt(output,"Ändern",null,"soft",PickFolder);
            reset=ButtonAt(output,"Standard",null,"link",delegate {destination=null;Sync();});
            show=ButtonAt(details,"Alle Spurdetails","list","soft",delegate {
                if(queue.Items.Count>0 && queue.SelectedItems.Count==0)queue.Items[0].Selected=true;
                Details();
            });
            info.AutoEllipsis=true;info.UseMnemonic=false;info.BackColor=Theme.Page;info.ForeColor=Dim;
            info.TextAlign=ContentAlignment.MiddleLeft;
            queue.ForeColor=Ink;queue.BackColor=Theme.Panel;queue.View=View.Details;queue.BorderStyle=BorderStyle.None;
            queue.FullRowSelect=true;queue.HeaderStyle=ColumnHeaderStyle.None;queue.ShowItemToolTips=true;
            queue.HideSelection=false;queue.OwnerDraw=true;queue.SmallImageList=rowSize;
            queue.Columns.Add("Dateiname",260);queue.Columns.Add("Prüfergebnis",340);
            queue.AccessibleName="Warteschlange";queue.DrawColumnHeader+=delegate(object s,DrawListViewColumnHeaderEventArgs e){e.DrawDefault=false;};
            queue.DrawItem+=delegate(object s,DrawListViewItemEventArgs e){e.DrawDefault=false;};
            queue.DrawSubItem+=DrawCell;
            queue.SelectedIndexChanged+=delegate{details.Invalidate();show.Invalidate();};
            queue.DoubleClick+=delegate{Details();};
            queue.KeyDown+=delegate(object sender,KeyEventArgs e) {
                if(e.KeyCode==Keys.Enter)Details();
                if(e.KeyCode==Keys.Delete && job==null) {
                    foreach(ListViewItem item in queue.SelectedItems.Cast<ListViewItem>().ToArray())item.Remove();
                    Sync();
                }
            };
            tray.Controls.Add(queue);
            hero.Click+=Choose;
            tray.MouseClick+=delegate(object s,MouseEventArgs e){if(queue.Items.Count==0 && e.Y>P(54))Choose(s,e);};
            AllowDrop=true;
            DragEnter+=delegate(object s,DragEventArgs e) {
                e.Effect=job==null && e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            };
            DragDrop+=delegate(object s,DragEventArgs e) {
                if(job==null && e.Data.GetDataPresent(DataFormats.FileDrop))AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));
            };
            FormClosing+=delegate(object s,FormClosingEventArgs e) {
                if(job!=null){e.Cancel=true;closeWhenStopped=true;RequestStop();}
            };
            Shown+=delegate {DarkBar(this);StartCheck();};
            ready=true;AddFiles(args);ResumeLayout(true);
        }
        protected override void Dispose(bool disposing) {
            ready=false;
            if(disposing){hint.Dispose();rowSize.Dispose();if(art!=null)art.Dispose();}
            base.Dispose(disposing);
        }
        protected override void OnLayout(LayoutEventArgs levent) {
            base.OnLayout(levent);
            if(!ready || ClientSize.Width<=0 || ClientSize.Height<=0)return;
            int w=ClientSize.Width,h=ClientSize.Height;
            scale=Math.Min(screenDpi,Math.Min(w/940f,h/604f));
            LayoutCaption(scale);
            int top=BarHeight;
            h-=top;
            int left=Math.Min(P(220),Math.Max(P(182),w*17/100));
            int gap=P(16),margin=P(22),upper=margin+top;
            int right=Math.Min(P(335),Math.Max(P(244),w*237/1000));
            int x=left+margin,rx=w-margin-right,mid=rx-gap-x;
            int bottom=h+top-P(44),available=bottom-upper;
            int banner=Math.Min(available-P(172),Math.Max(P(268),(int)(available*.605f)));
            At(rail,0,top,left,h);
            At(hero,x,upper,mid,banner);
            At(tray,x,upper+banner+gap,mid,available-banner-gap);
            int lower=Math.Min(P(212),Math.Max(P(163),(int)(available*.307)));
            At(details,rx,upper,right,available-gap-lower);
            At(output,rx,bottom-lower,right,lower);
            At(info,x,bottom+P(7),w-x-margin,P(28));info.Font=Theme.FontAt(12.5f*scale,false);
            At(meter,x,bottom+P(3),w-x-margin,P(2));
            int sw=left-P(22);
            At(home,P(10),P(86),sw,P(38));
            for(int i=0;i<4;i++)At(profiles[i],P(10),P(new[]{170,210,293,333}[i]),sw,P(37));
            At(help,P(10),h-P(158),sw,P(37));
            At(about,P(10),h-P(118),sw,P(37));
            At(coffee,P(10),h-P(61),sw,P(39));
            int btnY=banner-P(64),pad=P(22),slot=P(10);
            int addW=P(148),sampleW=P(126);
            At(add,pad,btnY,addW,P(42));
            At(sample,pad+addW+slot,btnY,sampleW,P(42));
            At(start,pad+addW+sampleW+slot*2,btnY,Math.Min(P(165),mid-2*pad-addW-sampleW-2*slot),P(42));
            At(scan,mid-P(243),P(10),P(111),P(32));
            At(clear,mid-P(127),P(10),P(116),P(32));
            At(queue,P(10),P(55),mid-P(20),tray.Height-P(66));
            if(rowSize.ImageSize.Height!=P(38))rowSize.ImageSize=new Size(1,Math.Max(1,Math.Min(256,P(38))));
            int q=queue.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3;
            if(q>0){queue.Columns[0].Width=q*41/100;queue.Columns[1].Width=q-queue.Columns[0].Width;}
            At(show,P(18),details.Height-P(54),right-P(36),P(36));
            At(reset,right-P(98),P(11),P(85),P(32));
            int half=(right-P(44))/2;
            At(target,P(18),lower-P(54),half,P(36));
            At(open,P(26)+half,lower-P(54),half,P(36));
            Invalidate(true);
        }
        void RailPaint(Graphics g) {
            int w=rail.Width,h=rail.Height;
            using(var shade=new LinearGradientBrush(new Rectangle(0,0,w,h),Theme.Hex(0x141419),Theme.Hex(0x211827),83f)) {
                shade.InterpolationColors=new ColorBlend {Positions=new[]{0f,.26f,.58f,1f},Colors=new[]{
                    Theme.Hex(0x131318),Theme.Hex(0x1d1721),Theme.Hex(0x15151f),Theme.Hex(0x251b26)}};
                g.FillRectangle(shade,0,0,w,h);
            }
            using(var pen=new Pen(Theme.Line))g.DrawLine(pen,w-1,0,w-1,h);
            PutMark(g,P(17),P(21),P(36));
            T(g,"CodecFit",P(63),P(15),w-P(68),P(27),18,Ink,true);
            T(g,"v1.2.0",P(64),P(41),w-P(69),P(18),12,Dim);
            Theme.Rule(g,P(15),P(73),w-P(30));
            Section(g,"Automatisch",P(137),P(102));
            Section(g,"Manuell",P(260),P(78));
            Section(g,"Mehr",h-P(190),P(60));
            Theme.Rule(g,P(15),h-P(74),w-P(30));
        }
        void Section(Graphics g,string value,int y,int line) {
            T(g,value,P(18),y,rail.Width-P(32),P(23),12,Dim);
            Theme.Rule(g,line,y+P(13),rail.Width-P(18)-line);
        }
        void HeroPaint(Graphics g) {
            int w=hero.Width,h=hero.Height;
            var state=g.Save();
            using(var shape=Theme.Round(new Rectangle(0,0,w,h),P(14))) {
                g.SetClip(shape,CombineMode.Intersect);
                float zoom=Math.Max((float)w/art.Width,(float)h/art.Height);
                int iw=(int)Math.Ceiling(art.Width*zoom),ih=(int)Math.Ceiling(art.Height*zoom);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(art,(w-iw)/2,(int)((h-ih)*.2f),iw,ih);
                using(var grad=new LinearGradientBrush(new Rectangle(0,-1,w,h+2),Color.Transparent,Color.Black,90f)) {
                    grad.InterpolationColors=new ColorBlend {Positions=new[]{0f,.30f,.58f,.8f,1f},Colors=new[]{
                        Color.FromArgb(25,6,6,14),Color.FromArgb(22,6,6,14),Color.FromArgb(112,8,7,18),
                        Color.FromArgb(213,12,11,20),Color.FromArgb(251,16,16,20)}};
                    g.FillRectangle(grad,0,0,w,h);
                }
            }
            g.Restore(state);
            int l=P(22);
            T(g,queue.Items.Count==0?"Videos prüfen":"Videos anpassen",l,h-P(151),w-l*2,P(43),28,Ink,true);
            string caption=queue.Items.Count==0?"Videos hier ablegen oder über den Button auswählen.":
                "Infuse Free  ·  "+profiles[selectedProfile].Text+"  ·  "+queue.Items.Count+(queue.Items.Count==1?" Video":" Videos");
            T(g,caption,l,h-P(110),w-2*l,P(28),14,Ink);
        }

        void TrayPaint(Graphics g) {
            int w=tray.Width,h=tray.Height;
            Theme.Fill(g,tray.ClientRectangle,P(12),Theme.Panel);
            string title="Warteschlange"+(queue.Items.Count==0?"":"  ·  "+queue.Items.Count);
            T(g,title,P(18),P(8),w-P(262),P(36),16,Ink,true);
            Theme.Rule(g,P(16),P(51),w-P(32));
            if(queue.Items.Count==0) {
                int cy=(h+P(51))/2;
                Theme.Fill(g,new Rectangle(P(21),cy-P(23),P(46),P(46)),P(9),Theme.Light);
                Theme.Symbol(g,"file",P(32),cy-P(12),P(24),Theme.Cyan);
                T(g,"Noch keine Videos",P(82),cy-P(25),w-P(96),P(24),14.5f,Ink,true);
                T(g,"Hier siehst du, welche Spuren angepasst werden.",P(82),cy,w-P(96),P(25),13,Dim);
            }
        }
        void DrawCell(object sender,DrawListViewSubItemEventArgs e) {
            Graphics g=e.Graphics;var b=e.Bounds;
            using(var bg=new SolidBrush(e.Item.Selected?Theme.Hex(0x293848):Theme.Panel)) g.FillRectangle(bg,b);
            Theme.Rule(g,b.X,b.Bottom-1,b.Width);
            if(e.ColumnIndex==0){
                Theme.Symbol(g,"file",b.X+P(8),b.Y+b.Height/2-P(8),P(16),e.Item.Selected?Theme.Cyan:Dim);
                T(g,e.Item.Text,b.X+P(34),b.Y,b.Width-P(44),b.Height,13,Ink,true);
            } else {
                Color status=e.Item.ForeColor;
                Theme.Symbol(g,"dot",b.X+P(1),b.Y+b.Height/2-P(8),P(16),status==Ink?Theme.Cyan:status);
                T(g,e.SubItem.Text,b.X+P(23),b.Y,b.Width-P(26),b.Height,12.5f,status);
            }
        }
        void DetailPaint(Graphics g) {
            int w=details.Width,h=details.Height,l=P(18);
            Theme.Fill(g,details.ClientRectangle,P(12),Theme.Panel);
            var row=queue.SelectedItems.Count>0?queue.SelectedItems[0]:queue.Items.Count>0?queue.Items[0]:null;
            var entry=row==null ? null : (Entry)row.Tag;
            Plan plan=entry==null?null:entry.Plan;
            T(g,row==null?"Ausgabeprofil":"Eingabeprofil",l,P(12),w-l*2,P(33),17,Ink,true);
            Theme.Rule(g,l,P(54),w-l*2);
            if(plan!=null && entry.Error==null) {
                bool small=h<P(400);
                int labelWidth=Math.Min(P(84),w/3);
                T(g,plan.ContainerLabel,w-l-labelWidth,P(12),labelWidth,P(33),13,Theme.Cyan,true,TextFormatFlags.Right);
                T(g,row.Text,l,P(59),w-2*l,P(26),13.5f,Dim);
                int videoY=P(small?86:94);
                T(g,plan.VideoLabel,l,videoY,w-2*l,P(24),15,Ink,true);
                T(g,plan.VideoFormat,l,videoY+P(23),w-2*l,P(22),12.5f,Dim);
                int aY=videoY+P(small?53:64);
                Theme.Rule(g,l,aY,w-2*l);
                int count=plan.AudioInfo.Length;
                T(g,"Tonspuren  ·  "+count,l,aY+P(5),w-l*2,P(25),14,Ink,true);
                int first=aY+P(33);
                int space=h-P(64)-first;
                if(count==0)T(g,"Keine Tonspur vorhanden",l,first,w-2*l,P(30),13,Dim);
                int capacity=Math.Max(1,space/P(43));
                int shown=count>capacity ? Math.Max(1,(space-P(23))/P(43)) : count;
                int stride=Math.Min(P(59),(space-(shown<count?P(23):0))/Math.Max(1,shown));
                for(int i=0;i<shown;i++) {
                    var track=plan.AudioInfo[i];int y=first+stride*i;
                    string identity=track.Codec+" · "+track.Layout;
                    T(g,(i+1).ToString("00")+"   "+identity,l,y,w-2*l,P(22),13.5f,Ink,true);
                    int actionWidth=(w-2*l)*56/100;
                    T(g,track.Language,l,y+P(21),w-2*l-actionWidth,P(20),12.5f,Dim);
                    T(g,track.ActionText,w-l-actionWidth,y+P(21),actionWidth,P(20),12.5f,
                        track.Copy?Mint:Theme.Cyan,true,TextFormatFlags.Right);
                }
                if(shown<count)T(g,"+ "+(count-shown)+" weitere",l,h-P(86),w-2*l,P(22),12.5f,Dim);
                return;
            }
            T(g,row==null ? profiles[selectedProfile].Text : row.Text,l,P(64),w-l*2,P(27),15,Ink,true);
            T(g,row==null ? "Für Infuse Free" : profiles[selectedProfile].Text,l,P(90),w-l*2,P(22),12,Dim);
            int startY=P(123),step=Math.Min(P(72),(h-startY-P(59))/3);
            string img, audio, subs;
            if(entry!=null && entry.Error!=null) {
                img="Prüfung fehlgeschlagen"; audio="Details per Doppelklick"; subs="Keine Ausgabe";
            } else if(entry!=null) {
                img="Wird geprüft …";audio="Wird geprüft …";subs="Noch offen";
            } else {
                img=new[]{"Originalbild beibehalten","Bis Full HD und SDR","Originalbild beibehalten","H.264 bis 1080p60"}[selectedProfile];
                audio=selectedProfile<2?"Dolby und DTS zu AAC":"AAC-Stereo";
                subs=selectedProfile<2?"Nur bei Bedarf exportieren":selectedProfile==2?"MKV für alle Videos":"MP4 für alle Videos";
            }
            DetailLine(g,startY,step,"file","Bild",img);
            DetailLine(g,startY+step,step,"audio","Ton",audio);
            DetailLine(g,startY+2*step,step,"folder","Ausgabe",subs);
        }
        void DetailLine(Graphics g,int y,int step,string glyph,string label,string value) {
            int h=Math.Min(P(36),step-P(6)),l=P(18),cy=y+step/2;
            if(h<4)return;
            Theme.Fill(g,new Rectangle(l,cy-h/2,h,h),P(7),Theme.Light);
            Theme.Symbol(g,glyph,l+h/2-P(9),cy-P(9),P(18),Theme.Cyan);
            int x=l+h+P(11);
            T(g,label,x,cy-P(22),details.Width-x-l,P(21),12,Dim);
            T(g,value,x,cy-P(2),details.Width-x-l,P(24),13.5f,Ink,true);
        }
        void OutputPaint(Graphics g) {
            int w=output.Width,l=P(18);
            Theme.Fill(g,output.ClientRectangle,P(12),Theme.Panel);
            T(g,"Zielordner",l,P(12),w-P(119),P(33),17,Ink,true);
            Theme.Rule(g,l,P(54),w-l*2);
            int cy=(output.Height-P(4))/2;
            T(g,destination==null?"Unterordner „Infuse“":destination,l,cy-P(23),w-2*l,P(24),14,Ink,true,TextFormatFlags.PathEllipsis);
            T(g,destination==null?"Neben der jeweiligen Quelldatei":"Gemeinsames Ziel für alle Videos",l,cy+P(1),w-2*l,P(23),12.5f,Dim);
        }
        void Choose(object sender, EventArgs e)
        {
            if(job!=null) return;
            using(var d = new OpenFileDialog { Title="Videos auswählen", Multiselect=true, CheckFileExists=true,
                Filter="Videodateien|*.mp4;*.m4v;*.mkv;*.mov;*.avi;*.webm;*.ts;*.mts;*.m2ts;*.mpg;*.mpeg;*.wmv;*.asf;*.flv;*.vob;*.ogv;*.3gp;*.mxf;*.divx;*.m2v;*.h264;*.hevc|Alle Dateien|*.*" })
                if(d.ShowDialog(this)==DialogResult.OK) AddFiles(d.FileNames);
        }

        void AddFiles(string[] files)
        {
            var names = new HashSet<string>(queue.Items.Cast<ListViewItem>().Select(row=>((Entry)row.Tag).Source), StringComparer.OrdinalIgnoreCase);
            bool skipped=false;
            foreach (string file in files) {
                if (!File.Exists(file)) {skipped=true; continue;}
                string full = Path.GetFullPath(file);
                if (!names.Add(full)) continue;
                var row = new ListViewItem(new[]{Path.GetFileName(full),"Bereit"}) { Tag=new Entry { Source=full }, ToolTipText=full };
                queue.Items.Add(row);
            }
            Sync();
            if(skipped) info.Text="Bitte einzelne Videodateien wählen. Ordner und fehlende Dateien wurden übersprungen.";
            if(IsHandleCreated && Visible) RunBatch(true,false,true);
        }

        void PickFolder(object sender,EventArgs e)
        {
            using(var d=new FolderBrowserDialog {Description="Zielordner für alle Ausgaben auswählen",ShowNewFolderButton=true}) {
                if(destination!=null) d.SelectedPath=destination;
                if(d.ShowDialog(this)==DialogResult.OK) {destination=d.SelectedPath; Sync();}
            }
        }

        void Sync()
        {
            int n=queue.Items.Count;
            bool busy=job!=null;
            var entries=queue.Items.Cast<ListViewItem>().Select(row=>(Entry)row.Tag).ToArray();
            int pending=entries.Count(t=>t.Plan!=null && !t.Plan.Skip && !t.Completed && t.Error==null);
            int unclear=entries.Count(t=>t.Plan!=null && t.Plan.Skip && t.Plan.Uncertain);
            int skipped=entries.Count(t=>t.Plan!=null && t.Plan.Skip && !t.Plan.Uncertain);
            int errors=entries.Count(t=>t.Error!=null);
            int ready=entries.Count(t=>t.Completed);
            queue.Visible=n>0;
            add.Enabled=target.Enabled=!busy;
            for(int i=0;i<profiles.Length;i++) {
                profiles[i].Enabled=!busy;
                profiles[i].Active=i==selectedProfile;
                profiles[i].Invalidate();
            }
            clear.Enabled=!busy && n>0;reset.Enabled=!busy && destination!=null;
            scan.Enabled=!busy && n>0 && tools!=null;
            show.Enabled=n>0 && !busy;show.Text="Alle Spurdetails";
            open.Enabled=lastFolder!=null;
            hint.SetToolTip(output,destination??"Unterordner „Infuse“ neben jeder Quelle");
            sample.Enabled=!busy && entries.Any(t=>t.Plan!=null) && tools!=null;
            start.Enabled=busy || (pending>0 && tools!=null);
            start.Text=busy?"Abbrechen":pending>0?pending+" anpassen":"Anpassen";
            start.Glyph=busy?"stop":"play";start.Look=busy?"stop":pending>0?"main":"soft";
            add.Look=pending==0?"main":"soft";
            meter.Value=0;
            info.Text=tools==null ? "FFmpeg und FFprobe fehlen. Klicke auf „Hilfe“." :
                (n==0 ? "Die Prüfung läuft lokal auf diesem PC. Originaldateien bleiben erhalten." :
                String.Join("    ·    ",new[]{pending>0 ? pending+" anzupassen":null,skipped>0?skipped+" unverändert":null,
                    unclear>0 ? unclear+" am Apple TV testen":null,ready>0?ready+" gespeichert":null,errors>0?errors+" Fehler":null,
                    entries.Any(t=>t.Plan==null && t.Error==null)?"Prüfung ausstehend":null}.Where(t=>t!=null)));
            Invalidate(true);
        }

        void OpenCoffee(object sender,EventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(CoffeeUrl) { UseShellExecute=true }); }
            catch(Exception) { MessageBox.Show(this,"Der Browser konnte nicht geöffnet werden.\n\n"+CoffeeUrl,"Buy me a coffee"); }
        }

        internal static Form AboutPanel()
        {
            float s;
            using(var g=Graphics.FromHwnd(IntPtr.Zero))s=g.DpiX/96f;
            var box=new DarkWindow { Text="Über CodecFit",Resizable=false,BackColor=Theme.Page, ForeColor=Ink,
                StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,
                MaximizeBox=false, MinimizeBox=false, ClientSize=new Size((int)(478*s),(int)(382*s)) };
            box.LayoutCaption(s);
            var body=new Sheet {Bounds=new Rectangle(0,box.BarHeight,box.ClientSize.Width,box.ClientSize.Height-box.BarHeight)};
            box.Controls.Add(body);
            body.Painter=delegate(Graphics g) {
                Func<int,int> q=i=>(int)(i*s);
                Action<string,int,int,int,float,Color,bool> line=(label,x,y,h,sz,c,bold)=>
                    Theme.Text(g,label,new Rectangle(q(x),q(y),q(452-x),q(h)),sz*s,c,bold);
                PutMark(g,q(24),q(25),q(48));
                line("CodecFit",87,18,35,23,Ink,true);
                line("Version 1.2.0   ·   Windows",88,52,22,13,Dim,false);
                Theme.Rule(g,q(26),q(94),q(426));
                line("Gecodet von Andreas Böhler",26,111,35,18,Ink,true);
                line("CodecFit prüft deine Videos lokal und bereitet sie für",26,155,25,14,Dim,false);
                line("Infuse Free auf dem Apple TV vor.",26,177,25,14,Dim,false);
                line("Die Analyse und Umwandlung übernehmen FFprobe",26,213,25,14,Dim,false);
                line("und FFmpeg. Unabhängig von Apple und Firecore.",26,235,25,14,Dim,false);
                line("© 2026 Andreas Böhler",26,283,36,13,Dim,false);
            };
            var close=ButtonAt(body,"Schließen",null,"main",delegate{box.Close();});
            close.S=s;close.SetBounds((int)(329*s),(int)(283*s),(int)(123*s),(int)(38*s));
            box.AcceptButton=close; box.CancelButton=close;
            box.Shown+=delegate{DarkBar(box);};
            return box;
        }
        void ShowAbout(object sender,EventArgs e)
        {
            using (var box=AboutPanel()) box.ShowDialog(this);
        }

        void ShowHelpText(object sender, EventArgs e)
        {
            ShowTextBox("CodecFit   ·   Hilfe",
                "1. Wähle dein Apple-TV-Modell und ziehe Videos ins Fenster. Die Automatik prüft Bild und Tonspuren. Doppelklick zeigt die geplanten Änderungen.\n\n"+
                "2. „Anpassen“ verarbeitet nur Dateien mit Änderungen. Passende Spuren werden kopiert. Dolby- und DTS-Ton wird zu AAC, wenn möglich mit gleicher Kanalzahl. Bei passenden Dateien entfällt die Kopie.\n\n"+
                "3. Die Prüfung basiert auf Dateidaten. „30 s testen“ erstellt auf Wunsch einen Ausschnitt. Spiele ihn direkt in Infuse auf dem Apple TV ab. Bei Problemen kannst du das manuelle MP4-Profil ausprobieren.\n\n"+
                "Die manuellen Profile exportieren jede Datei. „Neu prüfen“ setzt die Liste zurück. Entf entfernt einzelne Einträge.\n\n"+
                "„Buy me a coffee“ öffnet PayPal.Me im Browser. Die Unterstützung ist freiwillig.\n\n"+
                (tools==null ? "Benötigt werden FFmpeg 8 und FFprobe im Windows-Suchpfad (PATH)." : "FFmpeg und FFprobe liegen in\n"+tools));
        }

        void Details()
        {
            if(queue.SelectedItems.Count==0)return;
            var row=queue.SelectedItems[0];
            var entry=(Entry)row.Tag;
            if(entry.Plan==null || entry.Error!=null) {
                ShowTextBox("Dateidetails",entry.Source+"\n\n"+(entry.Error??row.SubItems[1].Text));
                return;
            }
            using(var dialog=TrackPanel(entry.Source,entry.Plan,entry.Output))dialog.ShowDialog(this);
        }

        DarkWindow DialogFrame(string title,int width,int height) {
            var area=Screen.FromControl(this).WorkingArea;
            var dialog=new DarkWindow {Text=title,Resizable=false,StartPosition=FormStartPosition.CenterParent,
                MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,
                ClientSize=new Size(Math.Min(P(width),area.Width-P(28)),Math.Min(P(height),area.Height-P(32)))};
            dialog.LayoutCaption(scale);
            var done=ButtonAt(dialog,"Schließen",null,"main",delegate{dialog.Close();});
            At(done,dialog.ClientSize.Width-P(148),dialog.ClientSize.Height-P(56),P(126),P(36));
            dialog.CancelButton=done;
            return dialog;
        }
        void ShowTextBox(string title,string text) {
            using(var dialog=DialogFrame(title,638,510)) {
                var content=new RichTextBox {Text=text,ReadOnly=true,BackColor=Theme.Page,ForeColor=Ink,
                    Font=Theme.FontAt(14*scale,false),BorderStyle=BorderStyle.None,DetectUrls=false,
                    ScrollBars=RichTextBoxScrollBars.Vertical};
                At(content,P(24),dialog.BarHeight+P(20),dialog.ClientSize.Width-P(48),dialog.ClientSize.Height-dialog.BarHeight-P(92));
                dialog.Controls.Add(content);
                dialog.ShowDialog(this);
            }
        }
        internal Form TrackPanel(string source,Plan plan,string result) {
            int n=plan.AudioInfo.Length;
            var box=DialogFrame("CodecFit   ·   Alle Spurdetails",765,Math.Min(690,432+Math.Max(1,n)*63));
            int w=box.ClientSize.Width,l=P(23),h=box.ClientSize.Height;
            var viewport=new Panel {AutoScroll=true,BackColor=Theme.Page};
            At(viewport,0,box.BarHeight,w,h-box.BarHeight-P(72));
            box.Controls.Add(viewport);
            int contentHeight=P(314+Math.Max(1,n)*63);
            var body=new Sheet();
            At(body,0,0,w-(contentHeight>viewport.Height?SystemInformation.VerticalScrollBarWidth:0),contentHeight);
            viewport.Controls.Add(body);
            body.Painter=delegate(Graphics g) {
                int bw=body.Width,inner=bw-2*l;
                T(g,Path.GetFileName(source),l,P(12),inner,P(34),19,Ink,true);
                T(g,source,l,P(46),inner,P(23),12.5f,Dim,false,TextFormatFlags.PathEllipsis);
                Theme.Fill(g,new Rectangle(l,P(79),inner,P(104)),P(9),Theme.Panel);
                int ix=l+P(16),split=l+inner*60/100;
                T(g,"EINGABEPROFIL",ix,P(89),split-ix,P(20),11.5f,Theme.Cyan,true);
                T(g,plan.ContainerLabel+"  ·  "+plan.VideoLabel,ix,P(111),split-ix-P(6),P(24),15,Ink,true);
                T(g,plan.VideoFormat,ix,P(135),split-ix-P(6),P(22),13.5f,Dim);
                T(g,plan.VideoDetails,ix,P(157),split-ix-P(6),P(20),12,Dim);
                T(g,result==null?"GEPLANTE AUSGABE":"AUSGABE",split,P(89),bw-l-split-P(8),P(20),11.5f,Theme.Cyan,true);
                string outputName=plan.Skip && result==null?"Originaldatei":(plan.Matroska?"MKV":"MP4");
                T(g,outputName,split,P(111),bw-l-split-P(8),P(24),15,Ink,true);
                T(g,plan.StripVision?"Basisspur übernehmen":plan.CopyVideo?"Bild unverändert":"H.264 bis Full HD",split,P(135),bw-l-split-P(8),P(22),13,Dim);
                T(g,"Untertitel   "+(plan.Skip && result==null?plan.SubtitleCount:plan.Subtitles.Length)+" von "+plan.SubtitleCount,
                    split,P(157),bw-l-split-P(8),P(20),12,Dim);
                int c1=l+P(43),c2=l+inner*38/100,c3=l+inner*72/100;
                T(g,"Tonspuren   ·   "+n,l,P(195),c2-l,P(27),15,Ink,true);
                T(g,"Eingang",c2,P(195),c3-c2,P(27),13,Dim,true);
                T(g,"Ausgang",c3,P(195),bw-l-c3,P(27),13,Dim,true);
                if(n==0)T(g,"Keine Tonspuren vorhanden.",l,P(236),inner,P(38),14,Dim);
                for(int i=0;i<n;i++) {
                    var track=plan.AudioInfo[i];int y=P(228+63*i);
                    Theme.Rule(g,l,y,inner);
                    T(g,(i+1).ToString("00"),l,y+P(8),P(39),P(24),13,Theme.Cyan,true);
                    T(g,track.Language,c1,y+P(8),c2-c1-P(10),P(24),14,Ink,true);
                    T(g,track.Title,c1,y+P(31),c2-c1-P(10),P(23),12.5f,Dim);
                    T(g,track.Codec+" · "+track.Layout,c2,y+P(8),c3-c2-P(10),P(24),14,Ink,true);
                    T(g,track.Extras,c2,y+P(31),c3-c2-P(8),P(23),12,Dim);
                    T(g,track.ActionText,c3,y+P(8),bw-l-c3,P(24),14,track.Copy?Mint:Theme.Cyan,true);
                }
                int line=P(228+Math.Max(1,n)*63);
                Theme.Rule(g,l,line,inner);
                T(g,plan.Summary,l,line+P(10),inner,P(24),13.5f,plan.Uncertain?Theme.Gold:Ink,true);
                T(g,result??(plan.Uncertain?"Bitte direkt in Infuse Free testen.":plan.Skip?"Keine Änderung am Original nötig.":"Alle Tonspuren bleiben einzeln anwählbar."),
                    l,line+P(35),inner,P(23),12.5f,Dim,false,TextFormatFlags.PathEllipsis);
            };
            if(result!=null) {
                var folder=ButtonAt(box,"Zielordner öffnen","folder","soft",delegate { Reveal(Path.GetDirectoryName(result)); });
                At(folder,l,h-P(56),P(186),P(36));
            }
            return box;
        }

        void Reveal(string dir)
        {
            try {
                if (Directory.Exists(dir)) Process.Start(new ProcessStartInfo(dir){ UseShellExecute=true });
                else MessageBox.Show(this,"Der Ordner ist nicht mehr erreichbar.");
            } catch (Exception ex) { MessageBox.Show(this,ex.Message,"Ordner öffnen"); }
        }

        void RequestStop()
        {
            start.Enabled=false; info.Text="Vorgang wird beendet …";
            job.Cancel();
        }

        void StartCheck() { RunBatch(true,false,false); }
        void BeginExport(bool test) { RunBatch(false,test,false); }

        async void RunBatch(bool check,bool test,bool additions)
        {
            if(job!=null || queue.Items.Count==0 || tools==null) return;
            var rows=queue.Items.Cast<ListViewItem>().ToArray();
            if(test) {
                var picked=queue.SelectedItems.Count>0 ? queue.SelectedItems[0] :
                    rows.FirstOrDefault(r=>((Entry)r.Tag).Plan!=null);
                if(picked==null || ((Entry)picked.Tag).Plan==null) {
                    info.Text="Bitte zum Testen eine erfolgreich geprüfte Datei auswählen.";
                    return;
                }
                rows=new[] {picked};
            } else if(!check) {
                rows=rows.Where(r=>{
                    var t=(Entry)r.Tag;
                    return t.Plan!=null && !t.Plan.Skip && !t.Completed && t.Error==null;
                }).ToArray();
            } else if(additions) {
                rows=rows.Where(r=>((Entry)r.Tag).Plan==null && ((Entry)r.Tag).Error==null).ToArray();
            }
            if(rows.Length==0) return;
            var profile=(Profile)selectedProfile;
            job=new CancellationTokenSource();
            var engine=new Converter(tools,job.Token);
            var active=job;
            Sync();
            int done=0, failed=0;
            foreach(var row in rows) {
                var entry=(Entry)row.Tag;
                if(check) {entry.Plan=null; entry.Completed=false;}
                entry.Output=entry.Error=null;
                row.SubItems[1].Text="Wartet"; row.ForeColor=Dim; row.ToolTipText=entry.Source;
            }
            try {
                for(int i=0;i<rows.Length;i++) {
                    if(job.IsCancellationRequested) break;
                    var row=rows[i];
                    var entry=(Entry)row.Tag;
                    row.EnsureVisible(); row.SubItems[1].Text="In Arbeit";
                    string prefix=(i+1)+" / "+rows.Length+"    ";
                    info.Text=prefix+"Datei wird geprüft …";
                    try {
                        if(check) {
                            Plan plan=await Task.Run(()=>engine.Assess(entry.Source,profile));
                            entry.Plan=plan; details.Invalidate();
                            row.SubItems[1].Text=plan.Summary;
                            row.ForeColor=plan.Uncertain?Theme.Gold:plan.Skip?Mint:Ink;
                            row.ToolTipText=plan.Explanation;
                            meter.Value=(i+1)*100/rows.Length; done++;
                            continue;
                        }
                        Result result=await Task.Run(()=>engine.Export(entry.Source,destination,profile,test,
                            delegate(string status,int pc) {
                                BeginInvoke((Action)delegate {
                                    if(job!=active || active.IsCancellationRequested || entry.Output!=null || entry.Error!=null) return;
                                    info.Text=prefix+status+(pc>=0?"    "+pc+" %":"");
                                    meter.Value=Math.Max(0,pc);
                                });
                            }));
                        if(result.Skipped) {
                            entry.Plan=await Task.Run(()=>engine.Assess(entry.Source,profile));
                            row.SubItems[1].Text=entry.Plan.Summary;
                            row.ToolTipText=entry.Plan.Explanation; row.ForeColor=Mint;
                            continue;
                        }
                        entry.Output=result.FileName;
                        if(!test) entry.Completed=true;
                        lastFolder=Path.GetDirectoryName(entry.Output); open.Enabled=true;
                        row.ToolTipText=entry.Output;
                        row.SubItems[1].Text=(test?"Test · ":"Fertig · ")+result.Details;
                        row.ForeColor=Mint; done++;
                    } catch(OperationCanceledException) {row.SubItems[1].Text="Abgebrochen";break;}
                    catch(Exception ex) {
                        entry.Error=ex.Message; row.ToolTipText=ex.Message;
                        row.ForeColor=Theme.Pink;
                        row.SubItems[1].Text="Fehler · Doppelklick für Details"; failed++;
                    }
                }
            } finally {
                bool stopped=job.IsCancellationRequested;
                job.Dispose(); job=null; Sync();
                foreach(var row in rows) if(row.SubItems[1].Text=="Wartet") {
                    var item=(Entry)row.Tag;
                    row.SubItems[1].Text=item.Plan==null?"Noch nicht geprüft":item.Plan.Summary;
                }
                meter.Value=stopped || done==0 ? 0 : 100;
                if(stopped) info.Text="Abgebrochen. Für einen neuen Durchlauf „Neu prüfen“ wählen.";
                else if(test && done>0) info.Text="Testdatei gespeichert. Klicke im Zielordner auf „Öffnen“, um den Ausschnitt zu finden.";
                else if(failed>0) info.Text+="    ·    Details per Doppelklick";
                if(closeWhenStopped) Close();
            }
        }
    }
}

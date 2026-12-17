using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using CodecFit;

class CheckUI {
    static int HitTest(Form form, int x, int y) {
        var pt=form.PointToScreen(new Point(x,y));
        var msg=Message.Create(form.Handle,0x84,IntPtr.Zero,(IntPtr)((pt.Y<<16)|(pt.X & 65535)));
        var args=new object[]{msg};
        typeof(DarkWindow).GetMethod("WndProc",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(form,args);
        return ((Message)args[0]).Result.ToInt32();
    }
    static void Embed(Form app) {
        var host=new Panel {Width=1400,Height=1200};
        app.TopLevel=false;
        host.Controls.Add(app);
        app.Visible=true;
        host.CreateControl();
        app.CreateControl();
        app.PerformLayout();
    }
    static void Render(Form app,string name) {
        using(var bm=new Bitmap(app.Width,app.Height)){
            app.DrawToBitmap(bm,new Rectangle(0,0,bm.Width,bm.Height));
            bm.Save("work/"+name+".png",ImageFormat.Png);
        }
    }

    [STAThread] public static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Control.CheckForIllegalCrossThreadCalls=true;
        using(var context=new ApplicationContext()) {
            EventHandler run=null;
            run=delegate {
                Application.Idle-=run;
                try { TestAll(); } finally { context.ExitThread(); }
            };
            Application.Idle+=run;
            Application.Run(context);
        }
    }

    static void TestAll() {
        using(var bm=new Bitmap(64,64)){
            using (var g=Graphics.FromImage(bm)){
                g.Clear(Color.FromArgb(13,35,52));
                Mark.Draw(g,64);
            }
            using(var ic=Icon.FromHandle(bm.GetHicon()))
            using(var file=File.Create("work/film.ico")) ic.Save(file);
        }
        using(var about=ExportWindow.AboutPanel()) {
            Embed(about);
            Render(about,"about");
        }
        using(var app=new ExportWindow(new string[0])){
            Embed(app);
            Console.WriteLine("Window: "+ app.Size);
            Render(app,"initial");
        }
        using(var app=new ExportWindow(new[]{"work/smartfixtures/UHD-HDR10-AC3-AAC.mkv","work/smartfixtures/AVC-DTS-AC3-FLAC.mkv","work/fixtures/Kompatibel.mp4","work/fixtures/Video VP9.webm"})){
            Embed(app);
            Render(app,"loaded");
            var cls=app.GetType();
            var options=BindingFlags.NonPublic|BindingFlags.Instance;
            var profile=(Key[])cls.GetField("profiles",options).GetValue(app);
            Console.WriteLine("Profil "+profile.Single(t=>t.Active).Text);
            Console.WriteLine("Synchronisationskontext: "+SynchronizationContext.Current);
            Application.DoEvents();
            if(cls.GetField("job",options).GetValue(app)==null) cls.GetMethod("StartCheck",options).Invoke(app,new object[0]);
            var scan=Stopwatch.StartNew();
            while (cls.GetField("job",options).GetValue(app)!=null && scan.ElapsedMilliseconds<18000) {
                Application.DoEvents(); Thread.Sleep(20);
            }
            Render(app,"checked");
            if(app.FormBorderStyle!=FormBorderStyle.None)throw new Exception("Native titlebar still enabled");
            var engine=new Converter(Converter.FindTools(),CancellationToken.None);
            var plan=engine.Assess("work/smartfixtures/AVC-DTS-AC3-FLAC.mkv",Profile.Auto);
            using(var tracks=app.TrackPanel(@"Videos\AVC-DTS-AC3-FLAC.mkv",plan,null)) {
                Embed(tracks);
                Render(tracks,"tracks");
            }
            var list=(ListView)cls.GetField("queue",options).GetValue(app);
            list.Items[1].Selected=true;
            Render(app,"multiaudio");
            list.Items[1].Selected=false;
            var size=app.ClientSize;
            var dpi=(float)cls.GetField("screenDpi",options).GetValue(app);
            var minimum=app.MinimumSize;
            app.MinimumSize=Size.Empty;
            foreach(var scale in new[]{1f,1.25f,1.5f,2f}) {
                cls.GetField("screenDpi",options).SetValue(app,scale);
                app.ClientSize=new Size((int)(960*scale),(int)(594*scale));
                app.PerformLayout();
                var rail=(Control)cls.GetField("rail",options).GetValue(app);
                var about=(Button)cls.GetField("about",options).GetValue(app);
                if(HitTest(app,app.ClientSize.Width/2,app.BarHeight/2)!=2 ||
                    HitTest(app,app.ClientSize.Width-23,app.BarHeight/2)!=1 ||
                    HitTest(app,app.ClientSize.Width-2,app.ClientSize.Height-2)!=17)
                    throw new Exception("Window actions overlap");
                if(!rail.ClientRectangle.Contains(about.Bounds))throw new Exception("About button clipped");
                foreach(Control other in rail.Controls) if(other!=about && about.Bounds.IntersectsWith(other.Bounds))
                    throw new Exception("About button overlap");
                Render(app,"dpi"+((int)(scale*100)));
            }
            app.MinimumSize=minimum;
            cls.GetField("screenDpi",options).SetValue(app,dpi);
            app.ClientSize=size;
            app.PerformLayout();
            Console.WriteLine("About 100/125/150/200 % OK");
            cls.GetField("destination",options).SetValue(app,"work/uitest");
            Console.WriteLine("Synchronisationskontext: "+SynchronizationContext.Current);
            cls.GetMethod("BeginExport",options).Invoke(app,new object[]{false});
            var watch=Stopwatch.StartNew();
            while (cls.GetField("job",options).GetValue(app)!=null && watch.ElapsedMilliseconds<18000) {
                Application.DoEvents(); Thread.Sleep(20);
            }
            var queue=(ListView)cls.GetField("queue",options).GetValue(app);
            foreach(ListViewItem row in queue.Items)Console.WriteLine(row.Text+" => "+row.SubItems[1].Text);
            Render(app,"finished");
            Console.WriteLine("Spendenziel "+ExportWindow.CoffeeUrl);
            var button=(Button)cls.GetField("start",options).GetValue(app);
            if(button.Text!="Anpassen" || button.Enabled)throw new Exception("Abschluss des Exports ausstehend.");
            profile[1].PerformClick();
            watch.Restart();
            while (cls.GetField("job",options).GetValue(app)!=null && watch.ElapsedMilliseconds<18000) {
                Application.DoEvents(); Thread.Sleep(20);
            }
            Console.WriteLine("HD: "+queue.Items[0].SubItems[1].Text);
            if(!queue.Items[0].SubItems[1].Text.Contains("H.264"))throw new Exception("HD-Profil wurde nicht angewendet.");
            Console.WriteLine("UI OK");
        }
    }
}

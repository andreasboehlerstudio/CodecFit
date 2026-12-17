using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using SpurCheck;

class CheckUI {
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
        using(var app=new ExportWindow(new[]{"work/smartfixtures/UHD-HDR10-AC3-AAC.mkv","work/fixtures/Bär & Löwe [DE].mkv","work/fixtures/Kompatibel.mp4","work/fixtures/Video VP9.webm"})){
            Embed(app);
            Render(app,"loaded");
            var cls=app.GetType();
            var options=BindingFlags.NonPublic|BindingFlags.Instance;
            var profile=(RadioButton[])cls.GetField("profiles",options).GetValue(app);
            Console.WriteLine("Profil "+profile.Single(t=>t.Checked).Text);
            Console.WriteLine("Synchronisationskontext: "+SynchronizationContext.Current);
            Application.DoEvents();
            if(cls.GetField("job",options).GetValue(app)==null) cls.GetMethod("StartCheck",options).Invoke(app,new object[0]);
            var scan=Stopwatch.StartNew();
            while (cls.GetField("job",options).GetValue(app)!=null && scan.ElapsedMilliseconds<18000) {
                Application.DoEvents(); Thread.Sleep(20);
            }
            Render(app,"checked");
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
            profile[1].Checked=true;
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

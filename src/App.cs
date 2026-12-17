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

[assembly: AssemblyTitle("SpurCheck")]
[assembly: AssemblyDescription("Videoprüfung und Export für Infuse Free. Gecodet von Andreas Böhler.")]
[assembly: AssemblyCompany("Andreas Böhler")]
[assembly: AssemblyProduct("SpurCheck")]
[assembly: AssemblyCopyright("© 2026 Andreas Böhler")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace SpurCheck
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

    internal sealed class Mark : Control
    {
        public static void Draw(Graphics g, float width)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(width/48f, width/48f);
            using (var mint = new SolidBrush(Color.FromArgb(78,232,210)))
            using (var line = new Pen(mint, 3f))
            {
                g.FillPolygon(mint, new[] {new Point(9,8),new Point(34,24),new Point(9,40)});
                line.StartCap = line.EndCap = LineCap.Round;
                g.DrawLines(line, new[] {new Point(24,7),new Point(42,19),new Point(42,29),new Point(24,41)});
            }
        }
        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics, Width); }
    }

    internal sealed class Meter : Control
    {
        int value;
        public int Value { set { this.value = value; Invalidate(); } }
        public Meter() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.FromArgb(222,231,236));
            using (var b = new SolidBrush(Color.FromArgb(0,142,128)))
                e.Graphics.FillRectangle(b,0,0,(int)(Width*value/100.0),Height);
        }
    }

    internal class ExportWindow : Form
    {
        internal const string CoffeeUrl = "https://paypal.me/andyboehler";
        const AnchorStyles Wide = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        const AnchorStyles Foot = AnchorStyles.Bottom | AnchorStyles.Left;
        const AnchorStyles RightFoot = AnchorStyles.Bottom | AnchorStyles.Right;
        const AnchorStyles RightTop = AnchorStyles.Top | AnchorStyles.Right;
        static readonly Color Ink = Color.FromArgb(13,35,52);
        static readonly Color Dim = Color.FromArgb(65,88,107);
        static readonly Color Mint = Color.FromArgb(0,111,101);
        static readonly Color Pale = Color.FromArgb(230,239,244);
        static readonly Font Regular = new Font("Segoe UI", 10f);
        static readonly Font Strong = new Font("Segoe UI Semibold", 10f);
        static readonly Font Small = new Font("Segoe UI", 9.5f);
        static readonly Font Heading = new Font("Segoe UI Semibold", 17f);
        readonly ListView queue = new ListView();
        readonly Meter meter = new Meter();
        readonly Panel empty = new Panel();
        readonly RadioButton[] profiles = new RadioButton[4];
        int selectedProfile;
        readonly Button add, clear, target, reset, open, sample, start, scan, coffee;
        readonly Label path, info, count, profileText;
        readonly ToolTip hint = new ToolTip();
        readonly string tools;
        string destination, lastFolder;
        CancellationTokenSource job;
        bool closeWhenStopped;

        class Entry
        {
            public string Source;
            public string Output;
            public string Error;
            public Plan Plan;
            public bool Completed;
        }

        static T Put<T>(Control parent, T c, int x, int y, int w, int h,
                         AnchorStyles anchors = AnchorStyles.Top | AnchorStyles.Left) where T: Control
        {
            c.SetBounds(x,y,w,h);
            c.Anchor = anchors;
            parent.Controls.Add(c);
            return c;
        }

        static Label Line(Control parent, string caption, int x, int y, int w, int h, Font font, Color ink,
                          AnchorStyles anchors = AnchorStyles.Top | AnchorStyles.Left)
        {
            return Put(parent, new Label { Text=caption, Font=font, ForeColor=ink, AutoEllipsis=true,
                UseMnemonic=false, TextAlign=ContentAlignment.MiddleLeft, BackColor=Color.Transparent },
                x,y,w,h,anchors);
        }

        static Button ActionButton(Control panel, string caption, int x, int y, int w, int h,
                                   AnchorStyles anchors, Color bg, Color fg, EventHandler click)
        {
            Button b = Put(panel, new Button { Text=caption, Font=Strong, ForeColor=fg, BackColor=bg,
                FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand, UseVisualStyleBackColor=false },
                x,y,w,h,anchors);
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor = bg == Mint ? Color.FromArgb(0,93,85)
                : (panel.BackColor == Ink ? Color.FromArgb(40,70,88) : Color.FromArgb(216,231,236));
            b.Click += click;
            return b;
        }

        public ExportWindow(string[] args)
        {
            SuspendLayout();
            Text = "SpurCheck  |  Infuse Free";
            Font = Regular;
            BackColor = Color.White;
            ForeColor = Ink;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96,96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(766,598);
            MinimumSize = Size;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tools = Converter.FindTools();
            var head = Put(this,new Panel { BackColor=Ink },0,0,766,82,Wide);
            Put(head,new Mark(),19,17,48,48);
            Line(head,"SpurCheck",80,9,298,36,Heading,Color.White);
            Line(head,"Für Infuse Free auf dem Apple TV",82,43,310,26,Regular,Color.FromArgb(190,216,229));
            ActionButton(head,"Über",387,23,72,36,RightTop,Color.FromArgb(30,57,75),Color.White,ShowAbout);
            ActionButton(head,"Hilfe",468,23,73,36,RightTop,Color.FromArgb(30,57,75),Color.White,ShowHelpText);
            coffee=ActionButton(head,"Buy me a coffee",553,23,185,36,RightTop,Color.FromArgb(255,195,77),Ink,OpenCoffee);
            coffee.FlatAppearance.MouseOverBackColor=Color.FromArgb(255,211,113);
            coffee.FlatAppearance.MouseDownBackColor=Color.FromArgb(251,170,57);
            coffee.Padding=new Padding(23,0,0,0);
            coffee.Paint+=DrawCoffee;
            coffee.AccessibleDescription="Freiwillig über PayPal.Me unterstützen. Öffnet den Standardbrowser.";
            hint.SetToolTip(coffee,"Freiwillig über PayPal.Me unterstützen\n"+CoffeeUrl);
            count = Line(this,"Videos",28,98,270,36,Strong,Ink,Wide);
            scan=ActionButton(this,"Neu prüfen",315,98,127,36,RightTop,Pale,Ink,delegate {StartCheck();});
            add = ActionButton(this,"+  Videos wählen",452,98,154,36,RightTop,Pale,Ink,Choose);
            clear = ActionButton(this,"Liste leeren",616,98,122,36,RightTop,Pale,Ink,delegate {queue.Items.Clear(); Sync();});
            Put(this,queue,28,147,710,134,Wide|AnchorStyles.Bottom);
            queue.Font=Regular; queue.View=View.Details; queue.FullRowSelect=true; queue.BorderStyle=BorderStyle.FixedSingle;
            queue.HeaderStyle=ColumnHeaderStyle.Nonclickable; queue.ShowItemToolTips=true; queue.HideSelection=false;
            queue.Columns.Add("Dateiname",292); queue.Columns.Add("Prüfergebnis",389);
            queue.Resize += delegate { ResizeColumns(); };
            queue.DoubleClick += delegate { Details(); };
            queue.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter) Details();
                if (e.KeyCode == Keys.Delete && job == null) {
                    foreach (ListViewItem item in queue.SelectedItems.Cast<ListViewItem>().ToArray()) item.Remove();
                    Sync();
                }
            };
            Put(this,empty,28,147,710,134,Wide|AnchorStyles.Bottom);
            empty.BackColor = Color.FromArgb(242,247,249);
            var dropTitle = Line(empty,"Videos hier ablegen",8,35,694,31,new Font("Segoe UI Semibold",13f),Ink,
                                 AnchorStyles.Left|AnchorStyles.Right);
            dropTitle.TextAlign = ContentAlignment.MiddleCenter;
            var dropHint = Line(empty,"Oder klicken und auswählen. Bild und Ton werden automatisch geprüft.",8,67,694,28,Regular,Dim,
                                AnchorStyles.Left|AnchorStyles.Right);
            dropHint.TextAlign = ContentAlignment.MiddleCenter;
            empty.Cursor=Cursors.Hand; empty.Click+=Choose; dropTitle.Click+=Choose; dropHint.Click+=Choose;
            empty.BringToFront();

            Line(this,"Profil",28,296,73,36,Strong,Ink,Foot);
            string[] profileNames={"Auto · Apple TV 4K","Auto · Apple TV HD","MKV · Stereo","MP4 · Full HD"};
            int[] left={105,276,447,595,743};
            for(int i=0;i<profiles.Length;i++) {
                var opt=Put(this,new RadioButton {Text=profileNames[i], Font=Strong, Appearance=Appearance.Button,
                    TextAlign=ContentAlignment.MiddleCenter, FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand,
                    Checked=i==0, ForeColor=i==0?Color.White:Ink, BackColor=Pale, UseVisualStyleBackColor=false },
                    left[i],296,left[i+1]-left[i]-5,36,Foot);
                opt.FlatAppearance.BorderSize=0;
                opt.FlatAppearance.CheckedBackColor=Ink;
                opt.FlatAppearance.MouseOverBackColor=i==0?Ink:Color.FromArgb(216,231,236);
                profiles[i]=opt;
                opt.CheckedChanged+=delegate {
                    opt.ForeColor=opt.Checked?Color.White:Ink;
                    opt.FlatAppearance.MouseOverBackColor=opt.Checked?Ink:Color.FromArgb(216,231,236);
                    if(!opt.Checked) return;
                    selectedProfile=Array.IndexOf(profiles,opt);
                    Sync(); StartCheck();
                };
            }
            profileText=Line(this,"",28,335,710,29,Regular,Dim,Foot|AnchorStyles.Right);
            Put(this,new Panel { BackColor=Pale },28,376,710,1,Foot|AnchorStyles.Right);
            Line(this,"Zielordner",28,390,95,34,Strong,Ink,Foot);
            path = Line(this,"",125,390,375,34,Regular,Dim,Foot|AnchorStyles.Right);
            target = ActionButton(this,"Ändern …",510,390,105,34,RightFoot,Pale,Ink,PickFolder);
            reset = ActionButton(this,"Standard",624,390,114,34,RightFoot,Pale,Ink,delegate {destination=null; Sync();});
            info = Line(this,"",28,441,710,31,Regular,Dim,Foot|AnchorStyles.Right);
            Put(this,meter,28,480,710,5,Foot|AnchorStyles.Right);
            open = ActionButton(this,"Ordner öffnen",28,505,149,44,Foot,Pale,Ink,delegate {Reveal(lastFolder);});
            sample = ActionButton(this,"30 s testen",377,505,146,44,RightFoot,Pale,Ink,delegate {BeginExport(true);});
            start = ActionButton(this,"Umwandeln",535,505,203,44,RightFoot,Mint,Color.White,delegate {
                if (job != null) RequestStop(); else BeginExport(false);
            });
            Line(this,"Originale bleiben erhalten. Doppelklick zeigt Spurdetails. Entf entfernt Einträge aus der Liste.",28,557,710,27,Small,Dim,Foot|AnchorStyles.Right);
            hint.SetToolTip(sample,"Die ersten 30 Sekunden des markierten oder ersten Videos speichern.");
            hint.SetToolTip(scan,"Bild und alle Tonspuren erneut prüfen, ohne Dateien zu schreiben.");
            hint.SetToolTip(add,"Mehrfachauswahl mit Strg oder Umschalt. Entfernen mit der Entf-Taste.");
            AllowDrop=true;
            DragEnter += delegate(object s, DragEventArgs e) {
                e.Effect = job == null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            DragDrop += delegate(object s, DragEventArgs e) {
                if (job == null && e.Data.GetDataPresent(DataFormats.FileDrop)) AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));
            };
            FormClosing += delegate(object s,FormClosingEventArgs e) {
                if(job != null) { e.Cancel=true; closeWhenStopped=true; RequestStop(); }
            };
            AddFiles(args);
            Shown+=delegate { StartCheck(); };
            ResumeLayout(true);
            ResizeColumns();
        }

        void ResizeColumns()
        {
            int width = queue.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 5;
            if (width > 200 && queue.Columns.Count == 2) {
                queue.Columns[0].Width = width*41/100; queue.Columns[1].Width=width-queue.Columns[0].Width;
            }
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
            empty.Visible=n==0; queue.Visible=n>0;
            count.Text=n==0 ? "Videos" : n==1 ? "1 Video" : n+" Videos";
            add.Enabled=target.Enabled=!busy;
            foreach(var opt in profiles) opt.Enabled=!busy;
            clear.Enabled=!busy && n>0; reset.Enabled=!busy && destination!=null;
            scan.Enabled=!busy && n>0 && tools!=null;
            path.Text=destination ?? "Unterordner „Infuse“ bei jedem Original";
            hint.SetToolTip(path,path.Text);
            profileText.Text=new[]{
                "Originalbild behalten, problematische Tonspuren in AAC umwandeln. Passende Dateien überspringen.",
                "Bild nur bei Bedarf auf Full HD oder SDR anpassen. Passende Tonspuren bleiben erhalten.",
                "Manueller Export für alle Dateien. Originalbild kopieren, Ton in AAC-Stereo ausgeben.",
                "Manueller Export für alle Dateien. H.264 bis 1080p, HDR wird zu SDR, Ton in AAC-Stereo."
            }[selectedProfile];
            open.Enabled=lastFolder!=null;
            sample.Enabled=!busy && entries.Any(t=>t.Plan!=null) && tools!=null;
            start.Enabled=busy || (pending>0 && tools!=null);
            start.Text=busy ? "Abbrechen" : pending>0 ? pending+" anpassen" : "Anpassen";
            start.BackColor=busy ? Color.FromArgb(161,54,49) : (start.Enabled ? Mint : Color.FromArgb(195,222,221));
            start.FlatAppearance.MouseOverBackColor=busy ? Color.FromArgb(130,46,43) : Color.FromArgb(0,93,85);
            meter.Value=0;
            info.Text=tools==null ? "FFmpeg und FFprobe fehlen. Klicke auf „Hilfe“." :
                (n==0 ? "Die Prüfung läuft lokal. Gewissheit gibt der Test auf deinem Apple TV." :
                String.Join("    ·    ",new[]{pending>0 ? pending+" anzupassen":null,skipped>0?skipped+" unverändert":null,
                    unclear>0 ? unclear+" am Apple TV testen":null,ready>0?ready+" gespeichert":null,errors>0?errors+" Fehler":null,
                    entries.Any(t=>t.Plan==null && t.Error==null)?"Prüfung ausstehend":null}.Where(t=>t!=null)));
        }

        static void DrawCoffee(object sender,PaintEventArgs e)
        {
            var b=(Button)sender;
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var saved=g.Save();
            float s=b.Height/36f;
            g.ScaleTransform(s,s);
            using(var pen=new Pen(Ink,1.8f)) {
                pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawArc(pen,27,15,7,7,-90,180);
                g.DrawLine(pen,15,15,29,15);
                g.DrawLine(pen,15,15,15,20);
                g.DrawArc(pen,15,15,14,10,0,180);
                g.DrawLine(pen,29,15,29,20);
                g.DrawLine(pen,14,28,31,28);
                g.DrawBezier(pen,20,12,22,10,18,10,20,8);
                g.DrawBezier(pen,24,12,26,10,22,10,24,8);
            }
            g.Restore(saved);
        }

        void OpenCoffee(object sender,EventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(CoffeeUrl) { UseShellExecute=true }); }
            catch(Exception) { MessageBox.Show(this,"Der Browser konnte nicht geöffnet werden.\n\n"+CoffeeUrl,"Buy me a coffee"); }
        }

        internal static Form AboutPanel()
        {
            var box=new Form { Text="Über SpurCheck", BackColor=Color.White, ForeColor=Ink, Font=Regular,
                StartPosition=FormStartPosition.CenterParent, FormBorderStyle=FormBorderStyle.FixedDialog,
                AutoScaleDimensions=new SizeF(96,96), AutoScaleMode=AutoScaleMode.Dpi, ShowInTaskbar=false,
                MaximizeBox=false, MinimizeBox=false, ClientSize=new Size(466,362) };
            var head=Put(box,new Panel {BackColor=Ink},0,0,466,83);
            Put(head,new Mark(),19,17,48,48);
            Line(head,"SpurCheck",80,9,355,36,Heading,Color.White);
            Line(head,"Version 1.1  ·  Windows",82,43,355,26,Regular,Color.FromArgb(190,216,229));
            Line(box,"Gecodet von Andreas Böhler",25,97,414,39,new Font("Segoe UI Semibold",13f),Ink);
            Line(box,"SpurCheck prüft deine Videodateien lokal und bereitet sie für Infuse Free auf dem Apple TV vor.",26,141,414,51,Regular,Dim);
            Line(box,"Die Analyse und Umwandlung übernehmen FFprobe und FFmpeg. Dieses unabhängige Projekt gehört weder zu Apple noch zu Firecore.",26,198,410,73,Regular,Dim);
            Put(box,new Panel {BackColor=Pale},26,282,414,1);
            Line(box,"© 2026 Andreas Böhler",26,297,246,39,Small,Dim);
            Button close=ActionButton(box,"Schließen",318,299,122,38,RightFoot,Mint,Color.White,delegate {box.Close();});
            box.AcceptButton=close; box.CancelButton=close;
            return box;
        }

        void ShowAbout(object sender,EventArgs e)
        {
            using (var box=AboutPanel()) box.ShowDialog(this);
        }

        void ShowHelpText(object sender, EventArgs e)
        {
            MessageBox.Show(this,
                "1. Wähle dein Apple-TV-Modell und ziehe Videos ins Fenster. Die Automatik prüft Bild und Tonspuren. Doppelklick zeigt die geplanten Änderungen.\n\n"+
                "2. „Anpassen“ verarbeitet nur Dateien mit Änderungen. Passende Spuren werden kopiert. Dolby- und DTS-Ton wird zu AAC, wenn möglich mit gleicher Kanalzahl. Bei passenden Dateien entfällt die Kopie.\n\n"+
                "3. Die Prüfung basiert auf Dateidaten. „30 s testen“ erstellt auf Wunsch einen Ausschnitt. Spiele ihn direkt in Infuse auf dem Apple TV ab. Bei Problemen kannst du das manuelle MP4-Profil ausprobieren.\n\n"+
                "Die manuellen Profile exportieren jede Datei. „Neu prüfen“ setzt die Liste zurück. Entf entfernt einzelne Einträge.\n\n"+
                "„Buy me a coffee“ öffnet PayPal.Me im Browser. Die Unterstützung ist freiwillig.\n\n"+
                (tools==null ? "Benötigt werden FFmpeg 8 und FFprobe im Windows-Suchpfad (PATH)." : "FFmpeg und FFprobe liegen in\n"+tools),
                "SpurCheck  ·  Hilfe",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }

        void Details()
        {
            if (queue.SelectedItems.Count==0) return;
            var item=queue.SelectedItems[0];
            var entry=(Entry)item.Tag;
            var msg=entry.Source+"\n\n"+(entry.Plan==null ? item.SubItems[1].Text : entry.Plan.Explanation)+
                "\n\n"+(entry.Error ?? entry.Output ?? "");
            if(entry.Output!=null) {
                if(MessageBox.Show(this,msg+"\n\nZielordner öffnen?", "Dateidetails",MessageBoxButtons.YesNo)==DialogResult.Yes)
                    Reveal(Path.GetDirectoryName(entry.Output));
            } else MessageBox.Show(this,msg,"Dateidetails");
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
                            entry.Plan=plan;
                            row.SubItems[1].Text=plan.Summary;
                            row.ForeColor=plan.Uncertain?Color.FromArgb(146,81,12):plan.Skip?Mint:Ink;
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
                        row.ForeColor=Color.FromArgb(155,54,48);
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
                else if(test && done>0) info.Text="Testdatei gespeichert. Mit „Ordner öffnen“ findest du den Ausschnitt.";
                else if(failed>0) info.Text+="    ·    Details per Doppelklick";
                if(closeWhenStopped) Close();
            }
        }
    }
}

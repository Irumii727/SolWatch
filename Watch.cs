using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Media;
using System.Linq;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;

[assembly: System.Reflection.AssemblyVersion("0.5.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.5.0.0")]
[assembly: System.Reflection.AssemblyProduct("SolWatch")]
namespace SolWatch {
    // A short, distinct three-note chime with a quiet interval. No external sound files.
    sealed class Chime : IDisposable {
        readonly MemoryStream wav=new MemoryStream();
        readonly SoundPlayer player;
        public Chime(){
            const int rate=22050, count=rate*5;
            var w=new BinaryWriter(wav);
            w.Write(new char[]{'R','I','F','F'});w.Write(36+count*2);w.Write(new char[]{'W','A','V','E','f','m','t',' '});
            w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(2*rate);w.Write((short)2);w.Write((short)16);
            w.Write(new char[]{'d','a','t','a'});w.Write(count*2);
            var notes=new double[]{659.25,880,1318.51,880,1318.51};
            for(int i=0;i<count;i++){
                double t=i/(double)rate;int k=(int)(t/.205);double s=0;
                if (k<notes.Length) {
                    double u=t-k*.205;
                    double env=Math.Max(0,Math.Min(1,Math.Min(u/.01,(.201-u)/.03)))*Math.Exp(-u*4);
                    s=env*Math.Sin(2*Math.PI*notes[k]*u);
                }
                w.Write((short)(16500*s));
            }
            w.Flush(); wav.Position=0;player=new SoundPlayer(wav);player.Load();
        }
        public void Play(bool repeat) {try {if(repeat)player.PlayLooping();else player.Play();} catch {SystemSounds.Exclamation.Play();}}
        public void Stop(){try{player.Stop();}catch{}}
        public void Dispose(){Stop();player.Dispose();wav.Dispose();}
    }

    sealed class Alarm : Form {
        readonly Scene scene;
        readonly int total;
        public readonly bool Demo;
        public readonly Signal Event;
        public DateTime End;
        protected override bool ShowWithoutActivation { get {return true;} }
        public Alarm(Signal s,bool demo,Icon icon) {
            Event=s;Demo=demo;int idx=Array.IndexOf(Radar.Targets,s.Name); total=idx<0?180:Radar.Seconds[idx];
            End=s.At.AddSeconds(total);
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
            StartPosition=FormStartPosition.Manual;BackColor=Style.Bg; ClientSize=new Size(446,204);
            Text=demo?"SolWatch test":"SolWatch • "+s.Name;Icon=icon;
            var a=Screen.PrimaryScreen.WorkingArea;Location=new Point(a.Right-Width-24,a.Top+(idx<0?252:35));
            scene=new Scene{Bounds=new Rectangle(12,12,422,128),Subject=s.Name,
                Kicker=demo?"SOLWATCH   /   TEST ALERT":idx<0?"SOLWATCH   /   MERCHANT":"SOLWATCH   /   RARE BIOME",Caption="estimated remaining"};
            Controls.Add(scene);
            var b=Style.Button(this,demo?"End test":"Dismiss alert",12,150,422,42,true);
            if(s.Name=="NULL"){BackColor=Color.Black;b.BackColor=Color.FromArgb(33,33,33);b.ForeColor=Color.White;}
            b.Click+=delegate{Close();};
            UpdateClock();
        }
        public void UpdateClock(){
            int seconds=Math.Max(0,(int)Math.Ceiling((End-DateTime.UtcNow).TotalSeconds));
            scene.Clock=Style.Clock(seconds);
            scene.Fraction=seconds/(float)total;scene.Redraw();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            using(var p=new Pen(Event.Name=="NULL"?Color.Gray:Style.For(Event.Name),2))e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);
        }
    }

    sealed class BiomeHistory : NightForm {
        readonly Radar radar;
        readonly Button[] filters=new Button[4];
        readonly Label[] totals=new Label[4];
        readonly Label footer, empty;
        readonly Scene scene;
        readonly ListBox rows;
        readonly Font nameFont=Style.Font(15,true), subFont=Style.Mono(13), rareFont=Style.Mono(12);
        int version=-1, mode=0;
        bool wasPaused;
        static readonly Dictionary<string,Color> palette=new Dictionary<string,Color>{
            {"NORMAL",Style.C("97A6C0")},{"RAINY",Style.C("78BCFF")},{"SNOWY",Style.C("D0F3FF")},
            {"HELL",Style.C("FF877E")},{"WINDY",Style.C("85DACA")},{"SAND STORM",Style.C("F8CC83")},
            {"STARFALL",Style.C("A3AEFF")},{"CORRUPTION",Style.C("D695F9")},{"HEAVEN",Style.C("FFE596")},
            {"LOST FOREST",Style.C("83DE99")}
        };
        public BiomeHistory(Radar source, Icon icon) {
            radar=source;
            Icon=icon;
            Text="Biome history   •   SolWatch";
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(610,696);
            MinimumSize=new Size(626,496);
            BackColor=Style.Bg;ForeColor=Style.Text; DoubleBuffered=true;
            scene=new Scene{Bounds=new Rectangle(26,18,558,112),Subject="BIOME HISTORY",Archive=true,Kicker="SOLWATCH   /   LOCAL TIME",
                Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
            Controls.Add(scene);
            string[] labels={"SPAWNS","RARE","NULL","CONCERTS"};
            for(int i=0;i<4;i++){
                int x=43+i*139;
                Style.Label(this,labels[i],x,141,125,20,12,Style.Muted,true);
                totals[i]=Style.Label(this,"0",x-2,157,124,35,24,i==0?Style.Text:i==1?Style.Violet:i==3?Style.Gold:Style.Mint,true);
            }
            string[] tabs={"Spawns","Rare only","All changes","Concerts"};
            int[] order={0,1,3,2};
            for(int i=0;i<4;i++){
                int option=order[i];
                filters[option]=Style.Button(this,tabs[option],26+141*i,201,135,36,false);
                filters[option].Click+=delegate{SelectView(option);};
            }
            Style.Label(this,"BIOME",64,247,210,29,11,Style.Muted,true);
            var dates=Style.Label(this,"DATE",319,247,100,29,11,Style.Muted,true);
            var times=Style.Label(this,"FIRST SEEN",428,247,120,29,11,Style.Muted,true);
            dates.Anchor=times.Anchor=AnchorStyles.Top|AnchorStyles.Right;
            times.TextAlign=ContentAlignment.MiddleRight;
            rows=new ListBox{Bounds=new Rectangle(26,278,558,356),BackColor=Style.Card,ForeColor=Style.Text,
                BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=44,IntegralHeight=false,
                AccessibleName="Biome changes, newest first",Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};
            rows.DrawItem+=DrawRow;
            rows.SelectedIndexChanged+=delegate{if(mode==3)Header();};
            Controls.Add(rows);
            empty=Style.Label(this,"Waiting for biome changes",36,300,420,45,15,Style.Muted,true);
            empty.BackColor=Style.Card;empty.BringToFront();
            footer=Style.Label(this,"",26,639,553,40,12,Style.Muted);
            footer.Anchor=AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
            KeyPreview=true;
            KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();};
            Resize+=delegate{UpdateMotion();};
            SelectView(0);
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            base.OnPaintBackground(e);
            using(var pen=new Pen(Style.Border))foreach(int x in new[]{164,303,442})e.Graphics.DrawLine(pen,x,146,x,187);
        }
        void DrawRow(object sender,DrawItemEventArgs e) {
            if(e.Index<0||e.Index>=rows.Items.Count)return;
            var item=(Signal)rows.Items[e.Index];
            var g=e.Graphics;
            bool rare=Radar.Rare(item.Name),concert=Radar.Concert(item.Name);
            Color c=Style.For(item.Name);
            if(!rare && !concert && !palette.TryGetValue(item.Name,out c))c=Style.Text;
            var rect=e.Bounds;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var b=new SolidBrush(selected?Style.C("304360"):rare?Style.C("242841"):e.Index%2==0?Style.Card:Style.C("121A2C")))
                g.FillRectangle(b,rect);
            int mid=rect.Top+rect.Height/2;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(Style.C("35455E"),1.5f))g.DrawLine(p,21,rect.Top,21,rect.Bottom);
            using(var b=new SolidBrush(c))g.FillEllipse(b,16,mid-5,10,10);
            if(rare||concert){using(var b=new SolidBrush(Style.C("242841")))g.FillEllipse(b,11,mid-10,20,20);Style.Glyph(g,item.Name,21,mid,c);}
            int dateX=ClientSize.Width-317, end=ClientSize.Width-88;
            var align=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g,item.Name,nameFont,new Rectangle(41,rect.Top,dateX-51,rect.Height),c,align);
            var t=item.At.ToLocalTime();
            TextRenderer.DrawText(g,t.ToString("MMM d, yyyy"),subFont,new Rectangle(dateX,rect.Top,121,rect.Height),Style.Muted,align);
            TextRenderer.DrawText(g,t.ToString("h:mm:ss tt"),subFont,new Rectangle(end-111,rect.Top,111,rect.Height),Style.Text,align|TextFormatFlags.Right);
            if(concert)TextRenderer.DrawText(g,"CONCERT",rareFont,new Rectangle(dateX-72,rect.Top,65,rect.Height),c,align);
            if(rare && dateX>=273)TextRenderer.DrawText(g,"RARE",rareFont,new Rectangle(dateX-61,rect.Top,47,rect.Height),Style.Violet,align);
            if(selected)e.DrawFocusRectangle();
        }
        public void UpdateMotion(){scene.Running=!wasPaused&&WindowState!=FormWindowState.Minimized;scene.Redraw();}
        void Header(){
            var pick=rows.SelectedItem as Signal;
            if(pick==null&&rows.Items.Count>0)pick=(Signal)rows.Items[0];
            scene.Kicker="ADO CONCERTS   /   LOCAL TIME";
            scene.Subject=pick!=null?pick.Name:"CONCERTS";
            scene.Caption=(wasPaused?"Paused  •  ":"")+rows.Items.Count+" entries"+(pick==null?"":"   •   "+pick.At.ToLocalTime().ToString("MMM d, h:mm:ss tt"));
            scene.Redraw();
        }
        public void SelectView(int option){
            mode=option;
            for(int i=0;i<filters.Length;i++){
                filters[i].BackColor=i==mode?Style.Mint:Style.Card;
                filters[i].ForeColor=i==mode?Style.Bg:Style.Text;
                filters[i].FlatAppearance.MouseOverBackColor=i==mode?Style.C("86FFDA"):Style.Border;
            }
            version=-1;Sync(wasPaused);
        }
        public void Sync(bool paused){
            if(radar.HistoryVersion==version && paused==wasPaused)return;
            wasPaused=paused;
            int top=rows.TopIndex;
            object first=version!=-1 && top>0 && top<rows.Items.Count ? rows.Items[top] : null;
            object selected=version!=-1?rows.SelectedItem:null;
            version=radar.HistoryVersion;
            var items=radar.Filter(mode).ToArray();
            rows.BeginUpdate();
            try{
                rows.Items.Clear(); rows.Items.AddRange(items);
                if(selected!=null)rows.SelectedItem=selected;
                rows.TopIndex=first==null?0:Math.Max(0,rows.Items.IndexOf(first));
            }finally{rows.EndUpdate();}
            empty.Text=mode==3?"No concert reports in the available logs":mode==1?"No rare spawns recorded yet":"No biome changes recorded yet";
            empty.Visible=items.Length==0;
            totals[0].Text=radar.Filter(0).Count().ToString("N0");
            totals[1].Text=radar.Filter(1).Count().ToString("N0");
            totals[3].Text=radar.Filter(3).Count().ToString("N0");
            totals[2].Text=radar.Timeline.Count(s=>s.Name=="NULL").ToString("N0");
            scene.Running=!paused&&WindowState!=FormWindowState.Minimized;scene.Caption=(paused?"Paused    •    ":"")+items.Length.ToString("N0")+(items.Length==1?" entry":" entries")+"    •    Newest first";
            scene.Redraw();
            if(mode==3){
                footer.Text=String.Join("   ",Radar.Concerts.Select(n=>n+" "+items.Count(x=>x.Name==n)));
                Header();return;
            }
            scene.Subject="BIOME HISTORY";scene.Kicker="SOLWATCH   /   LOCAL TIME";scene.Redraw();
            footer.Text=mode==2?"Includes NORMAL. Times come from the first log report of each change.":
                mode==1?"All rare biomes, even if their alarms are turned off.":"NORMAL is hidden. Choose All changes to see it.";
        }
        protected override void Dispose(bool disposing){
            if(disposing){nameFont.Dispose();subFont.Dispose();rareFont.Dispose();}
            base.Dispose(disposing);
        }
    }

    sealed class Watch : NightForm {
        readonly Radar radar=new Radar(Radar.DefaultFolder());
        readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=400};
        readonly NotifyIcon tray;
        readonly Chime sound=new Chime();
        readonly Label info, footer;
        readonly FeedLight status;
        readonly Scene scene;
        readonly CheckBox motion;
        readonly Label[] history=new Label[3], stamps=new Label[3];
        readonly CheckBox[] switches=new CheckBox[Radar.Targets.Length];
        readonly CheckBox audio, auto;
        readonly Button pause;
        readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Irumii","SolWatch");
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName="Irumii SolWatch";
        bool paused, quitting, first=true;
        public Alarm Popup, Shop;
        readonly Label readout;
        readonly CheckBox rin,jester;
        readonly List<Signal> shoppers=new List<Signal>();
        System.Threading.Tasks.Task<Notice> scan;
        DateTime nextFrame, scanStarted;
        readonly MerchantGate merchantGate=new MerchantGate();
        string savingError="";
        public string ShopState="Checking Roblox…";
        DateTime lastUi;
        string Prefs { get {return Path.Combine(folder,"alerts.txt");} }
        string Launch { get {return "\""+Application.ExecutablePath+"\" --tray";} }
        CheckBox Option(string name,int x,int y,int w,bool on,Color ink,bool bold) {
            var v=new Switch{Text=name,Tile=bold,Bounds=new Rectangle(x,y,w,bold?37:32),Font=Style.Font(bold?15:14,true),ForeColor=ink,
                Checked=on,BackColor=Style.Bg,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
            Controls.Add(v);return v;
        }
        Gallery gallery;
        void OpenGallery(){
            if(gallery==null||gallery.IsDisposed)gallery=new Gallery(Icon);
            gallery.Show();gallery.WindowState=FormWindowState.Normal;gallery.Activate();
        }
        BiomeHistory journal;
        int savedVersion;
        DateTime retryAt;
        string HistoryPath { get {return Path.Combine(folder,"biomes.tsv");} }
        bool historyError;
        void OpenLog(){
            if(journal==null || journal.IsDisposed)journal=new BiomeHistory(radar,Icon);
            journal.Sync(paused);
            journal.Show();
            journal.WindowState=FormWindowState.Normal;
            journal.Activate();
        }
        void SaveTimeline(DateTime now){
            if(savedVersion==radar.HistoryVersion || now<retryAt)return;
            try{radar.SaveHistory(HistoryPath); savedVersion=radar.HistoryVersion;historyError=false;}
            catch(IOException){historyError=true;retryAt=now.AddSeconds(30);}
            catch(UnauthorizedAccessException){historyError=true;retryAt=now.AddSeconds(30);}
        }
        internal Radar Source { get{return radar;} }
        public Watch(bool preview) {
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(558,724); DoubleBuffered=true;
            BackColor=Style.Bg; ForeColor=Style.Text; FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen; Text="Discord: @irumiiiiii (with 6 \"i\" incase you're wondering)";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Style.Label(this,"SOL'S RNG   /   Made by Irumii with love and care <3",73,39,430,23,12,Style.Muted);
            status=new FeedLight{Text="STARTING",Bounds=new Rectangle(380,13,155,22),Font=Style.Mono(13),ForeColor=Style.Mint,BackColor=Style.Bg};
            Controls.Add(status);
            scene=new Scene{Bounds=new Rectangle(22,71,514,140)};
            Controls.Add(scene);
            Style.Label(this,"Rare biomes",20,218,220,32,19,Style.Text,true);
            BiomeCards cards = null;
            var cardsButton = Style.Button(this, "Biome cards", 245, 215, 125, 30, false);
            cardsButton.Click += delegate { if (cards==null || cards.IsDisposed) { cards=new BiomeCards(radar, Icon); cards.Show(this); } else { cards.WindowState=FormWindowState.Normal; cards.Activate(); } };

            info=Style.Label(this,"",380,219,156,32,12,Style.Muted);info.TextAlign=ContentAlignment.MiddleRight;
            string[] prefs=new string[0];try{ if(!preview && File.Exists(Prefs))prefs=File.ReadAllLines(Prefs);}catch{}
            Style.Motion=prefs.Contains("motion=on")||(!prefs.Contains("motion=off")&&Style.Motion);
            for(int i=0;i<switches.Length;i++){
                int index=i;
                var v=switches[i]=Option(Radar.Targets[i],22+(i%2)*262,254+(i/2)*42,252,!prefs.Contains("off="+Radar.Targets[i]),Style.Colors[i],true);
                radar.Enabled[i]=v.Checked;
                v.CheckedChanged+=delegate {
                    radar.Enabled[index]=v.Checked;
                    if(!v.Checked && Popup!=null && Popup.Event.Name==Radar.Targets[index]) Popup.Close();
                    Save();RefreshUI();
                };
            }
            Style.Label(this,"Merchants",20,379,143,32,19,Style.Text,true);
            rin=Option("RIN",22,414,252,!prefs.Contains("off=RIN"),Style.For("RIN"),true);
            jester=Option("JESTER",284,414,252,!prefs.Contains("off=JESTER"),Style.For("JESTER"),true);
            readout=Style.Label(this,"Checking Roblox…",163,380,373,32,12,Style.Muted);readout.TextAlign=ContentAlignment.MiddleRight;
            rin.CheckedChanged+=MerchantChanged; jester.CheckedChanged+=MerchantChanged;
            Style.Label(this,"Recent rare spawns",20,461,234,33,19,Style.Text,true);
            var previewButton=Style.Button(this,"Scenes",261,462,99,32,false);
            previewButton.Click+=delegate{OpenGallery();};
            var log=Style.Button(this,"Biome history  →",369,462,167,32,false);
            log.Click+=delegate{OpenLog();};
            for(int i=0;i<3;i++){
                history[i]=Style.Label(this,i==0?"No rare spawns in recent logs":"",48,497+i*25,254,24,14,Style.Muted,true);
                stamps[i]=Style.Label(this,"",304,497+i*25,232,24,12,Style.Muted);stamps[i].TextAlign=ContentAlignment.MiddleRight;
            }
            audio=Option("Alarm sound",22,588,160,!prefs.Contains("mute"),Style.Text,false);
            audio.CheckedChanged+=delegate{if(!audio.Checked)sound.Stop();else if(Popup!=null || Shop!=null)sound.Play(Popup==null || !Popup.Demo);Save();};
            bool run=false;
            try{using(var key=Registry.CurrentUser.OpenSubKey(RunKey))run=key!=null && (string)key.GetValue(RunName)==Launch;}catch{}
            auto=Option("Start at Windows sign-in",328,588,209,run,Style.Text,false);
            motion=Option("Motion",196,588,117,Style.Motion,Style.Text,false);
            motion.CheckedChanged+=delegate{
                Style.Motion=motion.Checked;
                scene.Redraw();
                if(journal!=null&&!journal.IsDisposed)journal.UpdateMotion();
                if(gallery!=null&&!gallery.IsDisposed)gallery.UpdateMotion();
                if(Popup!=null)Popup.UpdateClock();if(Shop!=null)Shop.UpdateClock();
                Save();RefreshUI();
            };
            auto.Click+=delegate {
                try {using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                    if(auto.Checked)key.SetValue(RunName,Launch);else key.DeleteValue(RunName,false);
                }} catch {auto.Checked=!auto.Checked;MessageBox.Show("Windows could not change this sign-in setting.","SolWatch");}
            };
            var test=Style.Button(this,"Test NULL",22,630,168,46,true);
            pause=Style.Button(this,"Pause",200,630,148,46,false);
            var hide=Style.Button(this,"Hide to tray",358,630,178,46,false);
            test.Click+=delegate {if(Popup==null)Raise(new Signal("NULL",DateTime.UtcNow),true);else Popup.BringToFront();};
            pause.Click+=delegate {paused=!paused;pause.Text=paused?"Resume":"Pause";if(paused && Popup!=null)Popup.Close();if(paused && Shop!=null)Shop.Close();RefreshUI();};
            hide.Click+=delegate{Hide();};
            footer=Style.Label(this,"",21,682,518,33,12,Style.Muted);
            var menu=new ContextMenuStrip();menu.Items.Add("Open SolWatch",null,delegate{Reveal();});
            menu.Items.Add("Scene preview",null,delegate{OpenGallery();});
            menu.Items.Add("Biome history",null,delegate{OpenLog();});
            menu.Items.Add("Test Rin alert",null,delegate{if(Shop==null) Raise(new Signal("RIN",DateTime.UtcNow),true);});
            menu.Items.Add("Test Jester alert",null,delegate{if(Shop==null) Raise(new Signal("JESTER",DateTime.UtcNow),true);});
            menu.Items.Add("Silence alerts",null,delegate{if(Popup!=null)Popup.Close();if(Shop!=null)Shop.Close();});
            menu.Items.Add("Exit SolWatch",null,delegate{quitting=true;Close();});
            tray=new NotifyIcon {Icon=Icon,Text="SolWatch - starting",ContextMenuStrip=menu,Visible=!preview};
            tray.DoubleClick+=delegate{Reveal();};
            Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(!quitting && !preview && e.CloseReason==CloseReason.UserClosing) {e.Cancel=true;Hide();
                    tray.ShowBalloonTip(2500,"SolWatch",paused?"Paused in your tray.":"Monitoring in your tray. Right-click to exit.",ToolTipIcon.Info);}
            };
            FormClosed+=delegate{tick.Stop();if(gallery!=null&&!gallery.IsDisposed)gallery.Close();if(journal!=null&&!journal.IsDisposed)journal.Close();if(Popup!=null)Popup.Close();if(Shop!=null)Shop.Close();sound.Dispose();tray.Visible=false;tray.Dispose();};
            if(preview){ radar.Poll(DateTime.UtcNow);RefreshUI();return; }
            try {radar.Restore(HistoryPath); savedVersion=radar.HistoryVersion;}
            catch(IOException){historyError=true;} catch(UnauthorizedAccessException){historyError=true;}
            tick.Tick+=delegate{Step();};tick.Start();
        }

        void Save(){
            try {
                Directory.CreateDirectory(folder);
                var list=new List<string>();
                for(int i=0;i<switches.Length;i++)if(!switches[i].Checked)list.Add("off="+Radar.Targets[i]);
                if(!rin.Checked)list.Add("off=RIN");
                if(!jester.Checked)list.Add("off=JESTER");
                if(!audio.Checked)list.Add("mute");
                list.Add(motion.Checked?"motion=on":"motion=off");
                File.WriteAllLines(Prefs,list);savingError="";
            }catch {savingError="Preferences couldn't be saved for next time.";}
        }
        void MerchantChanged(object sender,EventArgs e) {
            if(Shop!=null && ((Shop.Event.Name=="RIN"&&!rin.Checked)||(Shop.Event.Name=="JESTER"&&!jester.Checked)))Shop.Close();
            Save();RefreshUI();
        }
        public void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();RefreshUI();}
        void Raise(Signal hit,bool demo) {
            bool trader=hit.Name=="RIN"||hit.Name=="JESTER";
            if(trader && Shop!=null)Shop.Close();
            if(!trader && Popup!=null)Popup.Close();
            var alert=new Alarm(hit,demo,Icon);
            if(trader)Shop=alert;else Popup=alert;
            alert.FormClosed+=delegate {
                if(trader)Shop=null;else Popup=null;
                if(Popup==null&&Shop==null)sound.Stop();
            };
            alert.Show();
            if(audio.Checked)sound.Play(!demo || (Shop!=null&&!Shop.Demo)||(Popup!=null&&!Popup.Demo));
            if(!demo)tray.ShowBalloonTip(5000,"SolWatch  •  "+hit.Name, trader ?
               "A merchant announcement was spotted. Check Sol's RNG." : "Rare biome detected. Switch to Roblox now!",ToolTipIcon.Info);
        }
        void CheckShop(DateTime now){
            if(!rin.Checked && !jester.Checked){ShopState="Off";return;}
            if(scan!=null && scan.IsCompleted){
                var result=scan.Status==System.Threading.Tasks.TaskStatus.RanToCompletion ? scan.Result : new Notice("Trying again");
                scan=null;
                ShopState=result.State;
                string name=result.Name;
                DateTime spotted;
                if((now-scanStarted).TotalSeconds<10 && merchantGate.Confirm(result,scanStarted,out spotted) &&
                   ((name=="RIN"&&rin.Checked)||(name=="JESTER"&&jester.Checked))) {
                    var hit=new Signal(name,spotted);
                    shoppers.Insert(0,hit);if(shoppers.Count>4)shoppers.RemoveAt(4);
                    Raise(hit,false);
                }
            }
            if(scan!=null && (now-scanStarted).TotalSeconds>8)ShopState="Capture stalled • check Roblox";
            if(scan==null && now>=nextFrame){
                scanStarted=now;
                nextFrame=now.AddMilliseconds(1450);
                scan=System.Threading.Tasks.Task.Run<Notice>(()=>Merchant.Scan());
            }
        }
        void Step(){
            DateTime now=DateTime.UtcNow;
            if(!paused) {
                radar.Poll(now);
                var hit=radar.TakeAlert(now);
                if(hit!=null)Raise(hit,false);
                CheckShop(now);
                SaveTimeline(now);
            }
            foreach(var alert in new[]{Popup,Shop}) {
                if(alert==null)continue;
                if((alert.Demo && (now-alert.Event.At).TotalSeconds>=8) || alert.End<=now ||
                  (!alert.Demo && alert==Popup && radar.Current!=alert.Event)) alert.Close();
                else alert.UpdateClock();
            }
            if(first || (now-lastUi).TotalMilliseconds>900 || now<lastUi) {
                first=false;lastUi=now; RefreshUI();
            }
        }
        void RefreshUI(){
            var now=DateTime.UtcNow;
            var active=radar.Current;
            int left=radar.Remaining(now);
            bool stale=(now-radar.LastReport).TotalMinutes>15;
            bool wait=active==null || stale || radar.Warning!="";
            string text=active==null?"WAITING":active.Name;
            status.Text=paused?"PAUSED":wait?"WAITING":"MONITORING";
            status.ForeColor=paused||wait ? Style.Gold : Style.Mint;
            scene.Subject=text;
            scene.Kicker=paused?"MONITOR PAUSED":Radar.Concert(text)?"ADO CONCERT   /   LAST REPORT":left>0?"RARE BIOME   /   ESTIMATE":"LAST REPORTED BIOME";
            scene.Caption=radar.Warning!=""?radar.Warning : active==null ? "Join a Sol's RNG server to begin." :
                "Last report  "+Style.Age(radar.LastReport)+(stale?"   •   Check Roblox":"");
            scene.Clock=left>0?Style.Clock(left)+" left":"";
            scene.Running=!paused;
            scene.Fraction=left>0?(float)left/Radar.Seconds[Array.IndexOf(Radar.Targets,text)]:-1;
            scene.Redraw();
            info.Text=radar.Enabled.Count(b=>b)+" / 6 ENABLED";
            readout.Text=paused?"Paused":ShopState;
            status.Sync();
            var historyList=radar.Filter(1).Take(3).Concat(shoppers).OrderByDescending(s=>s.At).Take(3).ToArray();
            for(int i=historyList.Length;i<3;i++){history[i].Text=i==0?"No rare spawns in history":"";stamps[i].Text="";}
            for(int i=0;i<historyList.Length;i++){
                var item=historyList[i];history[i].Text=item.Name;history[i].ForeColor=Style.For(item.Name);
                stamps[i].Text=item.At.ToLocalTime().ToString("MMM d    h:mm:ss tt");
            }
            Invalidate(new Rectangle(22,496,25,78));
            if(journal!=null && !journal.IsDisposed)journal.Sync(paused);
            footer.Text=historyError?"History is available in memory. Could not save to disk.":savingError!=""?savingError:paused?"Paused   /   Resume to check for new events.":
                "Log check  "+now.ToLocalTime().ToString("HH:mm:ss")+"   •   Right-click the tray icon to exit.";
            tray.Text=("SolWatch • "+(paused?"Paused":wait?"Waiting for log updates":"Last: "+text));
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Style.Bg);g.SmoothingMode=SmoothingMode.AntiAlias;
            if(e.ClipRectangle.IntersectsWith(new Rectangle(0,0,350,70))){
                Style.Halo(g,43,35,22);
                float w=Style.Display(g,"SOL",75,16,22,90,Style.Text);
                Style.Display(g,"WATCH",76+w,16,22,175,Style.Mint);
            }

            using(var pen=new Pen(Style.Border))g.DrawLine(pen,22,580,536,580);
            for(int i=0;i<3;i++)if(history[i]!=null&&history[i].Text!=""&&!history[i].Text.StartsWith("No "))
                Style.Glyph(g,history[i].Text,33,509+i*25,history[i].ForeColor);
        }
        internal sealed class BiomeCards : NightForm
        {
            readonly Radar source;
            readonly Scene artwork;
            readonly Button[] choices = new Button[Radar.Targets.Length];
            readonly Label duration, alerts, sightings, last;
            readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer { Interval = 1000 };
            int selected;
            public BiomeCards(Radar radar, Icon icon) {
                source = radar; Icon = icon; Text = "Biome cards | SolWatch";
                AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(558, 512);
                BackColor = Style.Bg; ForeColor = Style.Text; FormBorderStyle = FormBorderStyle.FixedSingle;
                MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
                Style.Label(this, "BIOME CARDS", 22, 18, 300, 30, 22, Style.Text, true);
                Style.Label(this, "Select a rare biome to explore", 22, 49, 500, 22, 13, Style.Muted);
                for (int i=0; i<choices.Length; i++) { int index=i; choices[i]=Style.Button(this, Radar.Targets[i], 22+(i%2)*262, 80+(i/2)*40, 252, 34, false); choices[i].Click+=delegate { SelectCard(index); }; }
                artwork = new Scene { Bounds = new Rectangle(22, 205, 514, 140), Running = false };
                Controls.Add(artwork);
                Style.Label(this, "SOLWATCH TIMER", 34, 360, 225, 18, 11, Style.Muted);
                duration = Style.Label(this, "", 34, 380, 225, 25, 18, Style.Text, true);
                Style.Label(this, "ALERTS", 296, 360, 225, 18, 11, Style.Muted);
                alerts = Style.Label(this, "", 296, 380, 225, 25, 18, Style.Text, true);
                Style.Label(this, "LOCAL HISTORY ENTRIES", 34, 420, 225, 18, 11, Style.Muted);
                sightings = Style.Label(this, "", 34, 440, 225, 25, 18, Style.Text, true);
                Style.Label(this, "LAST RECORDED", 296, 420, 225, 18, 11, Style.Muted);
                last = Style.Label(this, "", 296, 440, 225, 25, 15, Style.Text, true);
                Style.Label(this, "Local history: up to 1,000 recognized transitions", 22, 482, 514, 20, 11, Style.Muted);
                refresh.Tick += delegate { UpdateStats(); }; refresh.Start(); SelectCard(0);

            }
            internal void SelectCard(int index) {
                selected = index;
                for (int i=0; i<choices.Length; i++) { choices[i].BackColor=i==index?Style.Mint:Style.Card; choices[i].ForeColor=i==index?Style.Bg:Style.Text; choices[i].Invalidate(); }
                artwork.Subject = Radar.Targets[index]; artwork.Kicker = "RARE BIOME / CARD";
                artwork.Caption = "A closer look"; artwork.Clock = ""; artwork.Redraw();
                UpdateStats();

            }
            void UpdateStats() {
                string name = Radar.Targets[selected];
                duration.Text = Style.Clock(Radar.Seconds[selected]);
                alerts.Text = source.Enabled[selected] ? "Enabled" : "Disabled";
                var entries = source.Timeline.Where(s => s.Name == name).ToList();
                sightings.Text = entries.Count.ToString();
                last.Text = entries.Count == 0 ? "No entry yet" : entries[0].At.ToLocalTime().ToString("MMM d, yyyy  h:mm tt");

            }
            protected override void OnPaintBackground(PaintEventArgs e) { base.OnPaintBackground(e); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; for (int y=357; y<=417; y+=60) for (int x=22; x<=284; x+=262) Style.Box(e.Graphics, new RectangleF(x,y,252,54), 10, Style.Card, Style.Border); }
            protected override void Dispose(bool disposing) { if (disposing) refresh.Dispose(); base.Dispose(disposing); }

        }}
    static class App {
        [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
        static void Shot(Form form,string file) {
            form.StartPosition=FormStartPosition.Manual; form.Location=new Point(-12000,-12000); form.ShowInTaskbar=false;form.Show();Application.DoEvents();
            using(var image=new Bitmap(form.Width,form.Height)){
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                image.Save(file,System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        [STAThread]static void Main(string[] args){
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(args.Contains("--preview")){
                try {
                    using(var w=new Watch(true)) {
                        Shot(w,"dashboard.png");
                        using (var c=new Watch.BiomeCards(w.Source,w.Icon)) { for (int i=0; i<Radar.Targets.Length; i++) { c.SelectCard(i); Shot(c,"card"+i+".png"); } }
                        using(var h=new BiomeHistory(w.Source,w.Icon)){
                            Shot(h,"spawns.png");
                            h.SelectView(1);Shot(h,"rare.png");
                            h.SelectView(2);Shot(h,"all.png");
                            h.SelectView(3);Shot(h,"concerts.png");
                        }
                        using(var a=new Alarm(new Signal("NULL",DateTime.UtcNow),true,w.Icon))Shot(a,"popup.png");
                        File.WriteAllText("preview.log","ok");
                    }
                }catch(Exception ex){File.WriteAllText("preview.log",ex.ToString());}
                return;
            }
            bool created;
            using(var mutex=new Mutex(true,@"Local\Irumii.SolWatch.v1",out created)){
                if(!created){MessageBox.Show("SolWatch is already running. Double-click its mint star in the Windows tray.","SolWatch");return;}
                using(var main=new Watch(false)){
                    if(args.Contains("--tray"))main.Shown+=delegate{main.Hide();};
                    Application.Run(main);
                }
            }
        }
    }
}
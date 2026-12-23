using System;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName=".NET Framework 4.8")]
[assembly: AssemblyTitle("Streamer Life")]
[assembly: AssemblyProduct("Streamer Life — лаунчер")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace StreamerLife.Launcher
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Inherit the Windows Schannel policy, including future protocol versions. Never substitute
            // certificate validation and never pin weak/legacy TLS versions just to reach GitHub.
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.SystemDefault;
            UpdateHandoff.Run(args);
        }
    }

    internal sealed class LauncherForm : Form
    {
        readonly InstallStore store = new InstallStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StreamerLifeTrue","Launcher"));
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        readonly ReleaseClient client=new ReleaseClient(cachePath:Path.Combine(LauncherUpdates.DefaultRoot,"release-index-cache.json"));
        readonly Label metadata, dateLabel, status;
        readonly Button play, retry;
        readonly Panel progress;
        readonly ToolTip detail = new ToolTip();
        readonly Image art,brand;
        readonly Icon formIcon;
        readonly LauncherUpdates launcher=new LauncherUpdates(LauncherUpdates.DefaultRoot);
        readonly PollPlan schedule=new PollPlan();
        readonly System.Windows.Forms.Timer poll=new System.Windows.Forms.Timer(), tween=new System.Windows.Forms.Timer();
        Process gameProcess;
        int targetPercent, paintedPercent;
        bool checking, installing, switching, offlineStartupChecked, confirmedClosing, observedExternal, hadPoll;

        static readonly Color Bg = Color.FromArgb(17,17,19), White=Color.FromArgb(247,247,247),
            Quiet=Color.FromArgb(184,184,190), Silver=Color.FromArgb(230,230,232);

        public LauncherForm()
        {
            Text="Streamer Life";
            BackColor=Bg;ForeColor=White;Font=new Font("Segoe UI",9f);
            ClientSize=new Size(440,384);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterScreen;
            using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("launcher.ico"))
            using(var original=new Icon(raw))formIcon=(Icon)original.Clone();
            Icon=formIcon;ShowIcon=true;
            using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("brand.png"))
            using(var original=Image.FromStream(raw))brand=new Bitmap(original);
            using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("apartment.jpg"))
            using(var original=Image.FromStream(raw))art=new Bitmap(original);
            Controls.Add(new PictureBox{Image=brand,SizeMode=PictureBoxSizeMode.Zoom,Location=new Point(16,10),Size=new Size(30,30),TabStop=false,
                AccessibleName="Оригинальный знак Streamer Life"});
            LabelText("Streamer Life",52,5,220,39,19f,White,true);
            var launcherVersion=LabelText("Лаунчер v"+typeof(Program).Assembly.GetName().Version.ToString(3),278,12,145,27,9f,Quiet);
            launcherVersion.TextAlign=ContentAlignment.MiddleRight;
            var hero=new PictureBox{Image=art,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Bg,TabStop=false,
                Location=new Point(16,50),Size=new Size(408,187),AccessibleName="Постановочный рендер текущей квартиры без настольной лампы. Не игровой кадр."};
            Controls.Add(hero);
            LabelText("ИГРОВАЯ СБОРКА",18,248,200,18,8f,Quiet,true);
            var dateTitle=LabelText("ОБНОВЛЕНО",242,248,180,18,8f,Quiet,true);
            dateTitle.TextAlign=ContentAlignment.MiddleRight;
            metadata=LabelText("Нет сборки",17,264,210,29,17f,White,true);
            dateLabel=LabelText("—",234,266,188,25,11f,White);
            dateLabel.TextAlign=ContentAlignment.MiddleRight;
            Controls.Add(new Panel{BackColor=Color.FromArgb(52,52,55),Location=new Point(16,298),Size=new Size(408,1)});
            status=LabelText("Проверяем выпуски…",17,302,361,31,9f,Quiet);
            var track=new Panel{Location=new Point(16,335),Size=new Size(408,2),BackColor=Color.FromArgb(55,55,59)};
            progress=new Panel{Size=new Size(0,2),BackColor=Silver};track.Controls.Add(progress);Controls.Add(track);
            play=MakeButton("Играть",16,344,408,32,true);
            play.TabIndex=0;play.AccessibleName="Играть";play.AccessibleDescription="Запустить установленную сборку Streamer Life";
            AcceptButton=play;play.Click+=(_,__)=>Launch();
            retry=MakeButton("↻",383,302,40,30,false);retry.TabIndex=1;
            retry.AccessibleName="Повторить проверку";retry.AccessibleDescription="Повторить проверку доступности обновлений";
            retry.Click+=async (_,__)=>await RefreshBuild();
            detail.SetToolTip(retry,"Проверить обновления"); retry.Visible=false;
            play.Enabled=false;
            poll.Interval=PollPlan.CadenceSeconds*1000;poll.Tick+=async (_,__)=>{poll.Stop();await RefreshBuild();};
            tween.Interval=30;tween.Tick+=(_,__)=>PaintProgress();
            Shown+=async (_,__)=>await RefreshBuild();
            FormClosing+=(_,__)=>{confirmedClosing=true;poll.Stop();tween.Stop();lifetime.Cancel();};
            FormClosed+=(_,__)=>{poll.Dispose();tween.Dispose();gameProcess?.Dispose();client.Dispose();detail.Dispose();art.Dispose();brand.Dispose();formIcon.Dispose();};
        }

        Label LabelText(string text,int x,int y,int w,int h,float size,Color color,bool bold=false)
        {
            var label=new Label {Text=text,Location=new Point(x,y),Size=new Size(w,h),AutoEllipsis=true,
                ForeColor=color,BackColor=Bg,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),UseMnemonic=false};
            Controls.Add(label);return label;
        }
        Button MakeButton(string text,int x,int y,int w,int h,bool primary)
        {
            var button=new Button {Text=text,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,
                BackColor=primary?Silver:Bg,ForeColor=primary?Bg:Quiet,Cursor=Cursors.Hand,
                Font=new Font("Segoe UI",primary?10f:13f,FontStyle.Bold),UseVisualStyleBackColor=false};
            button.FlatAppearance.BorderSize=0;button.FlatAppearance.MouseOverBackColor=primary?Color.White:Color.FromArgb(63,63,69);
            Controls.Add(button);return button;
        }
        static void SetText(Label label,string value){if(label.Text!=value)label.Text=value;}
        void ShowInstalled(Installed installed)
        {
            bool running=GameRunning(),enabled=installed!=null&&!installing&&!running;
            if(play.Enabled!=enabled)play.Enabled=enabled;
            string title=running?"Игра запущена":"Играть";if(play.Text!=title)play.Text=title;
            if(installed==null){SetText(metadata,"Нет сборки");SetText(dateLabel,"—");return;}
            string date=DateTimeOffset.Parse(installed.Manifest.BuiltUtc,CultureInfo.InvariantCulture).ToLocalTime().ToString("dd.MM.yyyy  HH:mm");
            SetText(metadata,"v"+installed.Manifest.Version);SetText(dateLabel,date);
            detail.SetToolTip(metadata,"Игра v"+installed.Manifest.Version+" · "+date);
        }
        void Status(string msg){if(status.Text!=msg){status.Text=msg;detail.SetToolTip(status,msg);}}

        bool GameRunning()
        {
            if(observedExternal)return true;
            if(gameProcess==null)return false;
            try{return !gameProcess.HasExited;}catch(InvalidOperationException){return false;}
        }
        void DetectExternalGame()
        {
            observedExternal=false;
            foreach(var p in Process.GetProcessesByName("StreamerLifeTrue"))
                using(p) {try { if(!p.HasExited && store.OwnsGamePath(p.MainModule.FileName))observedExternal=true; }
                    catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){observedExternal=true;} }
        }
        void PaintProgress()
        {
            if(paintedPercent>=targetPercent){tween.Stop();return;}
            // Ease only towards bytes actually received; never animate an invented percentage.
            paintedPercent=Math.Min(targetPercent,paintedPercent+Math.Max(1,(targetPercent-paintedPercent+3)/4));
            progress.Width=progress.Parent.ClientSize.Width*paintedPercent/100;
        }
        async Task<bool> HandoffIfNew(LauncherCopy candidate)
        {
            if(candidate==null||!LauncherUpdates.Newer(candidate.Manifest,Assembly.GetExecutingAssembly().GetName().Version)||GameRunning())return false;
            Status("Открываем обновлённый лаунчер…");play.Enabled=false;installing=true;
            if(!await UpdateHandoff.Try(launcher,candidate,lifetime.Token))throw Wire.Bad("Новый лаунчер не открылся. Эта версия продолжает работать.");
            switching=true;Close();return true;
        }
        async Task RefreshBuild()
        {
            if(checking || confirmedClosing || IsDisposed)return;
            checking=true;poll.Stop();bool success=false;
            try
            {
                DetectExternalGame(); var installed=store.Current();ShowInstalled(installed);
                if(!offlineStartupChecked)
                {
                    offlineStartupChecked=true;
                    if(await HandoffIfNew(launcher.Current()))return;
                }
                if(!hadPoll&&installed==null&&!GameRunning())Status("Проверяем выпуски…");
                hadPoll=true;
                var latest=await client.PollLatest(lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                var self=latest.Launcher;var release=latest.Game;
                bool needsSelf=self!=null&&LauncherUpdates.Newer(self.Manifest,Assembly.GetExecutingAssembly().GetName().Version);
                bool needsGame=release!=null&&PollPlan.IsNewGame(installed?.Manifest,release.Manifest);
                DetectExternalGame();
                if(!PollPlan.MayInstall(GameRunning(),lifetime.IsCancellationRequested))
                {Status(needsSelf||needsGame?"Обновление будет установлено после игры.":"Игра запущена.");success=true;return;}
                var bar=new Progress<int>(p=>{if(!confirmedClosing&&!IsDisposed&&installing)
                {int next=Math.Max(0,Math.Min(100,p));if(next<targetPercent){paintedPercent=0;progress.Width=0;}targetPercent=next;tween.Start();}});
                var step=new Progress<string>(v=>{if(!confirmedClosing&&!IsDisposed&&installing)Status(v+"…");});
                if(needsSelf||needsGame){installing=true;play.Enabled=false;targetPercent=paintedPercent=0;}
                if(needsSelf)
                {
                    var copy=await launcher.Stage(self,client,bar,step,lifetime.Token);
                    if(await HandoffIfNew(copy))return;
                }
                if(needsGame)
                {
                    installed=await store.Update(release,client,bar,step,lifetime.Token);
                    if(lifetime.IsCancellationRequested)return;
                    Status("Сборка готова к запуску.");
                }
                else if(release==null)Status(installed==null?"Сборка пока недоступна. Проверяем автоматически.":"Установленная версия доступна офлайн.");
                else Status("Установлена последняя сборка.");
                success=true;
            }
            catch(OperationCanceledException){if(!lifetime.IsCancellationRequested)Failure("GitHub не ответил вовремя.");}
            catch(InvalidDataException e){Failure(e.Message);}
            catch(System.Net.Http.HttpRequestException e){Failure(ReleaseRequestFailure.Describe(e));}
            catch(System.Net.WebException e){Failure(ReleaseRequestFailure.Describe(e));}
            catch(SerializationException){Failure("Не удалось прочитать описание выпуска.");}
            catch(NotSupportedException){Failure("Windows не поддерживает формат пути сборки. Предыдущая версия сохранена.");}
            catch(IOException){Failure("Не удалось прочитать или записать файлы сборки.");}
            catch(UnauthorizedAccessException){Failure("Нет доступа к папке установки.");}
            catch(System.ComponentModel.Win32Exception){Failure("Windows не разрешила открыть обновлённый лаунчер.");}
            catch(Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException ||
                 e is System.Security.SecurityException || e is System.Security.Cryptography.CryptographicException || e is BadImageFormatException)
            {Failure("Не удалось проверить сборку.");}
            finally
            {
                checking=false;installing=false;
                if(!confirmedClosing&&!switching&&!IsDisposed)
                {
                    tween.Stop();if(progress.Width!=0)progress.Width=0;targetPercent=paintedPercent=0;ShowInstalled(store.Current());
                    if(success)retry.Visible=false;
                    poll.Interval=Math.Max(1000,(int)Math.Min(int.MaxValue,schedule.Delay(success,DateTime.UtcNow,client.RetryAfterUtc).TotalMilliseconds));
                    poll.Start();
                }
            }
        }
        void Failure(string reason)
        {
            if(IsDisposed || confirmedClosing || lifetime.IsCancellationRequested) return;
            var installed=store.Current();ShowInstalled(installed);
            Status(reason+(installed==null?"":" Можно играть офлайн.")); retry.Visible=true;
        }
        void Launch()
        {
            DetectExternalGame();
            if(installing||switching||confirmedClosing||GameRunning())return;
            var installed=store.Current();
            if(installed==null){Failure("Установленная игра не найдена.");return;}
            try
            {
                var info=new ProcessStartInfo(installed.Exe) {UseShellExecute=true,WorkingDirectory=installed.Folder};
                var process=Process.Start(info);
                if (process==null){Failure("Windows не удалось запустить игру.");return;}
                gameProcess?.Dispose();gameProcess=process;process.EnableRaisingEvents=true;
                process.Exited+=(_,__)=>{if(!IsDisposed&&IsHandleCreated&&!confirmedClosing)
                    try{BeginInvoke(new Action(()=>{if(!confirmedClosing){DetectExternalGame();ShowInstalled(store.Current());Status("Игра завершена.");_=RefreshBuild();}}));}
                    catch(InvalidOperationException){};};
                ShowInstalled(installed);Status(GameRunning()?"Игра запущена.":"Игра завершена.");
            }
            catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {Failure("Windows не удалось запустить игру.");}
        }
    }
}

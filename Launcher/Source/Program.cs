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
[assembly: AssemblyVersion("1.1.3.0")]
[assembly: AssemblyFileVersion("1.1.3.0")]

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
        readonly ReleaseClient client = new ReleaseClient();
        readonly Label metadata, status;
        readonly Button play, retry;
        readonly Panel progress;
        readonly ToolTip detail = new ToolTip();
        readonly Image art;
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
            BackColor=Bg; ForeColor=White; Font=new Font("Segoe UI",9f);
            ClientSize=new Size(424,359); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterScreen;
            using (var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("apartment.jpg"))
            using (var original=Image.FromStream(raw)) art=new Bitmap(original);
            var hero=new PictureBox { Image=art,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Bg,TabStop=false,
                Location=Point.Empty,Size=new Size(424,193),AccessibleName="Постановочный рендер: рабочее место стримера в квартире. Не игровой кадр." };
            Controls.Add(hero);
            LabelText("ДЛЯ WINDOWS   /   ×64",20,204,170,18,8f,Quiet,true);
            var launcherVersion=LabelText("Лаунчер v"+typeof(Program).Assembly.GetName().Version.ToString(3),211,204,192,18,8f,Quiet);
            launcherVersion.TextAlign=ContentAlignment.TopRight;
            launcherVersion.AccessibleName=launcherVersion.Text;
            LabelText("Streamer Life",18,218,360,40,23f,White,true);
            metadata=LabelText("Игра: сборки пока нет",20,265,388,19,9f,Quiet);
            status=LabelText("Проверяем выпуски…",20,288,380,19,9f,White);
            var track=new Panel {Location=new Point(20,312),Size=new Size(384,2),BackColor=Color.FromArgb(66,66,70)};
            progress=new Panel {Size=new Size(0,2),BackColor=Silver};track.Controls.Add(progress);Controls.Add(track);
            play=MakeButton("Играть",20,321,384,29,true);
            play.Click+=(_,__)=>Launch();
            retry=MakeButton("↻",371,221,33,28,false); retry.AccessibleName="Повторить проверку";
            retry.Click+=async (_,__)=>await RefreshBuild();
            detail.SetToolTip(retry,"Проверить обновления"); retry.Visible=false;
            play.Enabled=false;
            poll.Interval=60000;poll.Tick+=async (_,__)=>{poll.Stop();await RefreshBuild();};
            tween.Interval=30;tween.Tick+=(_,__)=>PaintProgress();
            Shown+=async (_,__)=>await RefreshBuild();
            FormClosing+=(_,__)=>{confirmedClosing=true;poll.Stop();tween.Stop();lifetime.Cancel();};
            FormClosed+=(_,__)=>{poll.Dispose();tween.Dispose();gameProcess?.Dispose();client.Dispose();detail.Dispose();art.Dispose();};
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
        void ShowInstalled(Installed installed)
        {
            play.Enabled=installed!=null&&!installing&&!GameRunning();
            play.Text=GameRunning()?"Игра запущена":"Играть";
            if(installed==null){ metadata.Text="Игра: сборки пока нет";return;}
            string date=DateTimeOffset.Parse(installed.Manifest.BuiltUtc,CultureInfo.InvariantCulture).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            metadata.Text="Игра: v"+installed.Manifest.Version+"    ·    Обновлено: "+date;
            detail.SetToolTip(metadata,metadata.Text);
        }
        void Status(string msg){ status.Text=msg;detail.SetToolTip(status,msg); }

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
            checking=true;poll.Stop();retry.Visible=false;bool success=false;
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
                var releases=await client.ListReleases(lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                var self=await client.Find(releases,true,lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                var release=await client.Find(releases,false,lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                bool needsSelf=self!=null&&LauncherUpdates.Newer(self.Manifest,Assembly.GetExecutingAssembly().GetName().Version);
                bool needsGame=release!=null&&(installed==null||installed.Manifest.Sha256!=release.Manifest.Sha256);
                DetectExternalGame();
                if(!PollPlan.MayInstall(GameRunning(),lifetime.IsCancellationRequested))
                {Status(needsSelf||needsGame?"Обновление будет установлено после игры.":"Игра запущена.");success=true;return;}
                var bar=new Progress<int>(p=>{if(!confirmedClosing&&!IsDisposed&&installing){targetPercent=Math.Min(100,p);tween.Start();}});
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
                    tween.Stop();progress.Width=0;targetPercent=paintedPercent=0;ShowInstalled(store.Current());
                    poll.Interval=Math.Max(1000,(int)schedule.Delay(success,DateTime.UtcNow,client.RetryAfterUtc).TotalMilliseconds);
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

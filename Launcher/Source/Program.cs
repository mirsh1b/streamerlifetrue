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
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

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
        readonly InstallStore legacy = new InstallStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue","Launcher"));
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        InstallStore store;
        PortableGameDirectory layout;
        ReleaseClient client;
        bool initialized, migrationTried;
        readonly Label metadata, dateLabel, status;
        readonly Button play, retry;
        readonly Panel progress;
        readonly ToolTip detail = new ToolTip();
        readonly Image art,brand;
        readonly Icon formIcon;
        LauncherUpdates launcher;
        SelfUpdateDeferral selfDeferral;
        bool selfNeedsManual;string attemptedSelf;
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
            retry.Click+=async (_,__)=>await RefreshBuild(true);
            detail.SetToolTip(retry,"Проверить обновления"); retry.Visible=false;
            play.Enabled=false;
            poll.Interval=PollPlan.CadenceSeconds*1000;poll.Tick+=async (_,__)=>{poll.Stop();await RefreshBuild();};
            tween.Interval=30;tween.Tick+=(_,__)=>PaintProgress();
            Shown+=async (_,__)=>await RefreshBuild();
            FormClosing+=(_,__)=>{confirmedClosing=true;poll.Stop();tween.Stop();lifetime.Cancel();};
            FormClosed+=(_,__)=>{poll.Dispose();tween.Dispose();gameProcess?.Dispose();client?.Dispose();detail.Dispose();art.Dispose();brand.Dispose();formIcon.Dispose();};
        }

        bool StartPortable()
        {
            var exe=Application.ExecutablePath;
            var known=PortableStartup.Inferred(exe,LauncherUpdates.DefaultRoot);
            bool redirected=known==null;
            string chosen=known;
            while(true)
            {
                if(chosen==null)
                {
                    using(var pick=new FolderBrowserDialog {Description="Выберите папку игры и лаунчера. Старые файлы останутся на месте.",ShowNewFolderButton=true})
                    {if(pick.ShowDialog(this)!=DialogResult.OK){Status("Папка не выбрана. Нажмите ↻, чтобы выбрать.");retry.Visible=true;return false;}chosen=pick.SelectedPath;}
                }
                try
                {
                    var p=new PortableGameDirectory(chosen);
                    var oldGames=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue","Launcher");
                    if(PortableStartup.Below(p.Root,LauncherUpdates.DefaultRoot)||PortableStartup.Below(p.Root,oldGames)||
                       string.Equals(p.Root,LauncherUpdates.DefaultRoot,StringComparison.OrdinalIgnoreCase)||
                       string.Equals(p.Root,oldGames,StringComparison.OrdinalIgnoreCase))
                        throw Wire.Bad("Выберите папку за пределами старой установки.");
                    PortableStartup.Prepare(p);
                    if(redirected)PortableStartup.EnsureBootstrap(p,exe);
                    layout=p;store=new InstallStore(layout,PlayerIsBusyNow);
                    launcher=new LauncherUpdates(PortableStartup.SelfRoot(p));
                    selfDeferral=new SelfUpdateDeferral(Path.Combine(p.Data,"deferred-launcher.json"));
                    client=new ReleaseClient(cachePath:Path.Combine(p.Data,"release-index-cache.json"));
                    initialized=true;
                    if(redirected)MessageBox.Show(this,"Открывайте лаунчер из выбранной папки:\n"+Path.Combine(p.Root,PortableStartup.BootstrapName),"Streamer Life",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    return true;
                }
                catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is ArgumentException||e is NotSupportedException)
                {
                    if(MessageBox.Show(this,"Эта папка недоступна или занята. Выбрать другую?","Streamer Life",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)
                    {Status("Установка остановлена. Выберите другую папку через ↻.");retry.Visible=true;return false;}
                    chosen=null;redirected=true;
                }
            }
        }
        async Task MigrateGame()
        {
            if(migrationTried||store.Current()!=null||GameRunning())return;
            migrationTried=true;var old=legacy.Current();
            if(old==null||!PortableMigration.CanImport(old.Manifest))return;
            if(MessageBox.Show(this,"Найдена старая игра. Скопировать проверенные файлы в выбранную папку без скачивания? Старая установка останется на месте.","Streamer Life",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            installing=true;play.Enabled=false;Status("Переносим файлы игры…");
            try{await Task.Run(()=>PortableMigration.Import(legacy,layout,PlayerIsBusyNow,null,lifetime.Token),lifetime.Token);}
            finally{installing=false;}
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
        bool PlayerIsBusyNow()
        {
            // A manually launched Player can begin during download/copy. Recheck right before the
            // atomic promotion; the minute-old observation used by the status label is insufficient.
            if(gameProcess!=null){try{if(!gameProcess.HasExited)return true;}catch(InvalidOperationException){}}
            foreach(var p in Process.GetProcessesByName("StreamerLifeTrue"))using(p)
            {
                try{if(!p.HasExited&&(layout.Owns(p.MainModule.FileName)||legacy.OwnsGamePath(p.MainModule.FileName)))return true;}
                catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){return true;}
            }
            return false;
        }
        void DetectExternalGame()
        {
            observedExternal=false;
            foreach(var p in Process.GetProcessesByName("StreamerLifeTrue"))
                using(p) {try { if(!p.HasExited && (store.OwnsGamePath(p.MainModule.FileName)||legacy.OwnsGamePath(p.MainModule.FileName)))observedExternal=true; }
                    catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){observedExternal=true;} }
        }
        void PaintProgress()
        {
            if(paintedPercent>=targetPercent){tween.Stop();return;}
            // Ease only towards bytes actually received; never animate an invented percentage.
            paintedPercent=Math.Min(targetPercent,paintedPercent+Math.Max(1,(targetPercent-paintedPercent+3)/4));
            progress.Width=progress.Parent.ClientSize.Width*paintedPercent/100;
        }
        async Task<bool> HandoffIfNew(LauncherCopy candidate,bool manualRetry)
        {
            if(candidate==null||!LauncherUpdates.Newer(candidate.Manifest,Assembly.GetExecutingAssembly().GetName().Version)||GameRunning())return false;
            if(attemptedSelf==candidate.Manifest.Sha256||!selfDeferral.Allows(candidate.Manifest,manualRetry))
            {selfNeedsManual=true;return false;}
            attemptedSelf=candidate.Manifest.Sha256;
            Status("Открываем обновлённый лаунчер…");play.Enabled=false;installing=true;
            try
            {
                if(await UpdateHandoff.Try(launcher,candidate,lifetime.Token))
                {switching=true;Close();return true;}
                if(lifetime.IsCancellationRequested)return false;
                selfDeferral.Record(candidate.Manifest);selfNeedsManual=true;
                return false;
            }
            catch(Exception error) when(!lifetime.IsCancellationRequested&&
                (error is System.ComponentModel.Win32Exception||error is IOException||error is InvalidDataException||
                 error is UnauthorizedAccessException||error is InvalidOperationException||error is NotSupportedException))
            {
                // Do not bypass Windows consent or continuously reopen the same warning.
                // The installed candidate remains verified, and the user can explicitly retry.
                selfDeferral.Record(candidate.Manifest);selfNeedsManual=true;return false;
            }
            finally
            {
                if(!switching&&!IsDisposed&&!confirmedClosing)
                {installing=false;ShowInstalled(store.Current());}
            }
        }
        async Task RefreshBuild(bool manualRetry=false)
        {
            if(checking || confirmedClosing || IsDisposed)return;
            checking=true;poll.Stop();bool success=false;selfNeedsManual=false;attemptedSelf=null;
            try
            {
                if(!initialized&&!StartPortable())return;
                selfNeedsManual=selfDeferral.Deferred!=null&&LauncherUpdates.Newer(selfDeferral.Deferred,Assembly.GetExecutingAssembly().GetName().Version);
                DetectExternalGame();await MigrateGame();if(lifetime.IsCancellationRequested)return;
                var installed=store.Current();ShowInstalled(installed);
                if(!offlineStartupChecked||manualRetry)
                {
                    offlineStartupChecked=true;
                    // Explicit retry may use the previously downloaded, fully verified
                    // candidate even when GitHub is currently offline.
                    var cached=manualRetry&&selfDeferral.Deferred!=null?launcher.Verified(selfDeferral.Deferred):null;
                    if(await HandoffIfNew(cached??launcher.Current(),manualRetry))return;
                }
                if(!hadPoll&&installed==null&&!GameRunning())Status("Проверяем выпуски…");
                hadPoll=true;
                var latest=await client.PollLatest(lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                var self=latest.Launcher;var release=latest.Game;
                bool needsSelf=self!=null&&LauncherUpdates.Newer(self.Manifest,Assembly.GetExecutingAssembly().GetName().Version);
                if(needsSelf&&!selfDeferral.Allows(self.Manifest,manualRetry)){selfNeedsManual=true;needsSelf=false;}
                if(needsSelf&&attemptedSelf==self.Manifest.Sha256){selfNeedsManual=true;needsSelf=false;}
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
                    if(await HandoffIfNew(copy,manualRetry))return;
                }
                if(needsGame)
                {
                    DetectExternalGame();
                    if(GameRunning()){Status("Обновление будет установлено после игры.");success=true;return;}
                    installing=true;play.Enabled=false;
                    installed=await store.Update(release,client,bar,step,lifetime.Token);
                    if(lifetime.IsCancellationRequested)return;
                    Status("Сборка готова к запуску.");
                }
                else if(release==null)Status(installed==null?"Сборка пока недоступна. Проверяем автоматически.":"Установленная версия доступна офлайн.");
                else Status("Установлена последняя сборка.");
                if(selfNeedsManual){Status("Автозапуск обновления лаунчера приостановлен. ↻ — повторить.");retry.Visible=true;}
                else if(latest.DiscoveryNotice!=null){Status(latest.DiscoveryNotice+(installed==null?"":" Можно играть."));retry.Visible=true;}
                success=latest.DiscoveryNotice==null;
            }
            catch(OptionalPatchPending){Status("Патч ещё публикуется. Можно играть в текущую версию.");success=true;}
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
                if(initialized&&!confirmedClosing&&!switching&&!IsDisposed)
                {
                    tween.Stop();if(progress.Width!=0)progress.Width=0;targetPercent=paintedPercent=0;ShowInstalled(store.Current());
                    if(selfNeedsManual)
                    {retry.Visible=true;retry.AccessibleDescription="Повторить открытие нового лаунчера; Windows может запросить подтверждение";detail.SetToolTip(retry,"Повторить запуск обновления лаунчера");}
                    else {if(success)retry.Visible=false;retry.AccessibleDescription="Повторить проверку доступности обновлений";detail.SetToolTip(retry,"Проверить обновления");}
                    poll.Interval=Math.Max(1000,(int)Math.Min(int.MaxValue,schedule.Delay(success,DateTime.UtcNow,client.RetryAfterUtc).TotalMilliseconds));
                    poll.Start();
                }
            }
        }
        void Failure(string reason)
        {
            if(IsDisposed || confirmedClosing || lifetime.IsCancellationRequested) return;
            var installed=store?.Current();ShowInstalled(installed);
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
                bool portableSaves=PortableStartup.SupportsPortableSaves(installed);
                if(portableSaves)
                {
                    string oldSave=PortableStartup.FindPriorCareer(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
                    if(PortableStartup.ShouldOfferLegacySave(oldSave,layout))
                    {
                        string origin=Path.GetFileName(Path.GetDirectoryName(oldSave));
                        var answer=MessageBox.Show(this,"Перенести сохранение карьеры "+origin+" в папку игры? Исходные профили останутся на месте. «Нет» начнёт новый профиль.","Streamer Life",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
                        if(answer==DialogResult.Cancel)return;
                        if(PlayerIsBusyNow())throw Wire.Bad("Сначала закройте уже запущенную игру.");
                        if(answer==DialogResult.Yes&&!PortableStartup.ImportSaves(oldSave,layout))throw Wire.Bad("Сохранение не перенесено. Существующие файлы сохранены. Проверьте папку Save.");
                        if(answer==DialogResult.No)PortableStartup.ChooseNewProfile(layout);
                    }
                }
                var info=new ProcessStartInfo(installed.Exe) {UseShellExecute=true,WorkingDirectory=installed.Folder,Arguments=PortableStartup.GameArguments(layout,portableSaves)};
                var process=Process.Start(info);
                if (process==null){Failure("Windows не удалось запустить игру.");return;}
                gameProcess?.Dispose();gameProcess=process;process.EnableRaisingEvents=true;
                process.Exited+=(_,__)=>{if(!IsDisposed&&IsHandleCreated&&!confirmedClosing)
                    try{BeginInvoke(new Action(()=>{if(!confirmedClosing){DetectExternalGame();ShowInstalled(store.Current());Status("Игра завершена.");_=RefreshBuild();}}));}
                    catch(InvalidOperationException){};};
                ShowInstalled(installed);Status(GameRunning()?"Игра запущена.":"Игра завершена.");
            }
            catch(Exception e) when (e is IOException || e is InvalidDataException || e is NotSupportedException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {Failure("Windows не удалось запустить игру.");}
        }
    }
}

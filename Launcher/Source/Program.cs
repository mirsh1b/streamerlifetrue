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

[assembly: AssemblyTitle("После шести • Streamer Life True")]
[assembly: AssemblyProduct("Streamer Life True Launcher")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace StreamerLife.Launcher
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            using (var single = new Mutex(true,@"Local\StreamerLifeTrue.Launcher.v1",out bool owner))
            {
                if (!owner) { MessageBox.Show("Лаунчер уже открыт.","После шести",MessageBoxButtons.OK,MessageBoxIcon.Information); return; }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new LauncherForm());
            }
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
        bool checking;
        static readonly Color Bg = Color.FromArgb(24,33,34), White=Color.FromArgb(239,239,229),
            Quiet=Color.FromArgb(181,195,186), Mint=Color.FromArgb(162,213,181);

        public LauncherForm()
        {
            Text="После шести  ·  Streamer Life True";
            BackColor=Bg; ForeColor=White; Font=new Font("Segoe UI",9f);
            ClientSize=new Size(424,359); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterScreen;
            using (var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("apartment.jpg"))
            using (var original=Image.FromStream(raw)) art=new Bitmap(original);
            var hero=new PictureBox { Image=art,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Bg,TabStop=false,
                Location=Point.Empty,Size=new Size(424,193),AccessibleName="Иллюстрация: рабочий стол в квартире на закате" };
            Controls.Add(hero);
            LabelText("STREAMER LIFE TRUE",20,204,290,18,8f,Quiet,true);
            LabelText("После шести",18,218,360,40,23f,White,true);
            metadata=LabelText("Версия: нет сборки    ·    Обновлено: —",20,265,388,19,9f,Quiet);
            status=LabelText("Проверяем выпуски…",20,288,380,19,9f,White);
            var track=new Panel {Location=new Point(20,312),Size=new Size(384,2),BackColor=Color.FromArgb(57,72,68)};
            progress=new Panel {Size=new Size(0,2),BackColor=Mint};track.Controls.Add(progress);Controls.Add(track);
            play=MakeButton("Играть",20,321,384,29,true);
            play.Click+=(_,__)=>Launch();
            retry=MakeButton("↻",371,221,33,28,false); retry.AccessibleName="Повторить проверку";
            retry.Click+=async (_,__)=>await RefreshBuild();
            detail.SetToolTip(retry,"Проверить обновления"); retry.Visible=false;
            play.Enabled=false;
            Shown+=async (_,__)=>await RefreshBuild();
            FormClosing+=(_,__)=>lifetime.Cancel();
            FormClosed+=(_,__)=>{client.Dispose();detail.Dispose();art.Dispose();lifetime.Dispose();};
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
                BackColor=primary?Mint:Bg,ForeColor=primary?Bg:Quiet,Cursor=Cursors.Hand,
                Font=new Font("Segoe UI",primary?10f:13f,FontStyle.Bold),UseVisualStyleBackColor=false};
            button.FlatAppearance.BorderSize=0;button.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(184,229,199):Color.FromArgb(42,56,52);
            Controls.Add(button);return button;
        }
        void ShowInstalled(Installed installed)
        {
            play.Enabled=installed!=null;
            if(installed==null){ metadata.Text="Версия: нет сборки    ·    Обновлено: —";return;}
            string date=DateTimeOffset.Parse(installed.Manifest.BuiltUtc,CultureInfo.InvariantCulture).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            metadata.Text="Версия: "+installed.Manifest.Version+"    ·    Обновлено: "+date;
            detail.SetToolTip(metadata,metadata.Text);
        }
        void Status(string msg){ status.Text=msg;detail.SetToolTip(status,msg); }

        async Task RefreshBuild()
        {
            if(checking || IsDisposed) return; checking=true;retry.Visible=false;
            try
            {
                var installed=store.Current();ShowInstalled(installed); Status("Проверяем обновления…");
                var release=await client.Latest(lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                if(release==null)
                { Status(installed==null?"Сборка пока недоступна.":"Установленная версия доступна офлайн."); retry.Visible=true;return; }
                if(installed!=null && installed.Manifest.Sha256==release.Manifest.Sha256)
                {Status("Установлена последняя сборка.");return;}
                var bar=new Progress<int>(p=>{if(!IsDisposed)progress.Width=progress.Parent.ClientSize.Width*Math.Min(100,p)/100;});
                var step=new Progress<string>(s=>{if(!IsDisposed)Status(s+"…");});
                installed=await store.Update(release,client,bar,step,lifetime.Token);
                if(lifetime.IsCancellationRequested)return;
                ShowInstalled(installed);Status("Сборка готова к запуску.");
            }
            catch(OperationCanceledException)
            { if(!lifetime.IsCancellationRequested) Failure("GitHub не ответил вовремя."); }
            catch(InvalidDataException e){Failure(e.Message);}
            catch(System.Net.Http.HttpRequestException){Failure("Не удалось связаться с GitHub.");}
            catch(SerializationException){Failure("Формат ответа GitHub не поддерживается.");}
            catch(IOException){Failure("Не удалось прочитать или записать файлы сборки.");}
            catch(UnauthorizedAccessException){Failure("Нет доступа к папке установки.");}
            catch(Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException ||
                 e is System.Security.SecurityException || e is System.Security.Cryptography.CryptographicException)
            {Failure("Не удалось проверить сборку.");}
            finally{ if(!IsDisposed){progress.Width=0;checking=false;} }
        }
        void Failure(string reason)
        {
            if(IsDisposed || lifetime.IsCancellationRequested) return;
            var installed=store.Current();ShowInstalled(installed);
            Status(reason+(installed==null?"":" Можно играть офлайн.")); retry.Visible=true;
        }
        void Launch()
        {
            var installed=store.Current();
            if(installed==null){Failure("Установленная игра не найдена.");return;}
            try
            {
                var info=new ProcessStartInfo(installed.Exe) {UseShellExecute=false,WorkingDirectory=installed.Folder};
                var process=Process.Start(info);
                if (process==null){Failure("Windows не удалось запустить игру.");return;}
                process.Dispose();Close();
            }
            catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {Failure("Windows не удалось запустить игру.");}
        }
    }
}

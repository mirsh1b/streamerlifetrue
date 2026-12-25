using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StreamerLife.Launcher
{
    internal static class UpdateHandoff
    {
        const string MutexName = @"Local\StreamerLifeTrue.Launcher.v1";
        static string EventName(string token) => @"Local\StreamerLifeTrue.Ready."+token;

        internal static void Run(string[] args)
        {
            string inferred=PortableStartup.Inferred(Application.ExecutablePath,LauncherUpdates.DefaultRoot);
            var store=new LauncherUpdates(inferred==null?LauncherUpdates.DefaultRoot:
                Path.Combine(inferred,"LauncherData","Self"));
            string ticket=args.Length==2&&args[0]=="--handoff"&&Wire.Hex(args[1],32)?args[1]:null;
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var mutex=new Mutex(false,MutexName))
            {
                bool acquired=false;
                try
                {
                    if(ticket==null)
                    {
                        acquired=Acquire(mutex,0);
                        if(!acquired){MessageBox.Show("Лаунчер уже открыт.","Streamer Life",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
                        Application.Run(new LauncherForm());return;
                    }
                    var installed=store.ReadTicket(ticket,Application.ExecutablePath);
                    if(installed==null)return;
                    using(var form=new LauncherForm())
                    using(var ready=EventWaitHandle.OpenExisting(EventName(ticket)))
                    {
                        // Only signal after our actual WinForms window, native handle, art and controls can be created.
                        var handle=form.Handle;
                        if(handle==IntPtr.Zero)return;
                        ready.Set();
                        acquired=Acquire(mutex,12000);
                        if(!acquired||store.ReadTicket(ticket,Application.ExecutablePath)==null)return;
                        form.Shown+=(_,__)=>{try{store.Activate(installed);}finally{store.RemoveTicket(ticket);}};
                        Application.Run(form);
                    }
                }
                catch(WaitHandleCannotBeOpenedException){/* Old instance cancelled the handoff. */}
                finally{if(acquired)mutex.ReleaseMutex();}
            }
        }
        static bool Acquire(Mutex mutex,int ms)
        {try{return mutex.WaitOne(ms);}catch(AbandonedMutexException){return true;}}

        public static async Task<bool> Try(LauncherUpdates store,LauncherCopy copy,CancellationToken cancel)
        {
            if(copy==null||store.Verified(copy.Manifest)==null)return false;
            string token=store.Ticket(copy.Manifest);bool accepted=false;
            try
            {
                using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,EventName(token)))
                using(var process=Process.Start(new ProcessStartInfo(copy.Exe)
                {UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(copy.Exe),Arguments="--handoff "+token}))
                {
                    if(process==null)return false;
                    accepted=await Task.Run(()=>WaitHandle.WaitAny(new[]{ready,cancel.WaitHandle},10000)==0);
                    // The running version stays open when the candidate could not initialise.
                    // Kill only our own just-started candidate in case it is stuck before signalling ready.
                    if(!accepted&&!process.HasExited)
                    {try{process.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
                    return accepted;
                }
            }
            finally{if(!accepted)store.RemoveTicket(token);}
        }
    }

}

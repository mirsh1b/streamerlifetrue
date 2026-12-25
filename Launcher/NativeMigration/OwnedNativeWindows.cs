using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

// Isolated CI fixture only. This never observes another process's modal or screen,
// nor acknowledges Windows/security/publisher dialogs. Classic WinForms dialogs may
// be absent from the root UIA child provider; use actual owned HWNDs and fixed text.
internal static class OwnedNativeWindows
{
    const string Caption="Streamer Life";
    const string MigrationPrompt="Найдена старая игра. Скопировать проверенные файлы в выбранную папку без скачивания? Старая установка останется на месте.";
    delegate bool EnumWindowProc(IntPtr hwnd,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumWindows(EnumWindowProc callback,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,EnumWindowProc callback,IntPtr state);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,StringBuilder text,int max);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr hwnd,uint command);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")]static extern int GetDlgCtrlID(IntPtr hwnd);
    [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr dialog,int id);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint message,IntPtr w,StringBuilder text,uint flags,uint milliseconds,out UIntPtr result);
    static bool Owned(Process p,IntPtr hwnd)
    {
        if(hwnd==IntPtr.Zero)return false;
        GetWindowThreadProcessId(hwnd,out uint pid);return pid==(uint)p.Id;
    }
    static List<IntPtr> Windows(Process p,IntPtr parent=default(IntPtr))
    {
        var result=new List<IntPtr>();
        EnumWindowProc callback=(hwnd,ignored)=>{if(Owned(p,hwnd))result.Add(hwnd);return true;};
        if(parent==IntPtr.Zero)EnumWindows(callback,IntPtr.Zero);
        else if(Owned(p,parent))EnumChildWindows(parent,callback,IntPtr.Zero);
        return result;
    }
    static string Class(Process p,IntPtr hwnd)
    {
        if(!Owned(p,hwnd))return "";
        var buf=new StringBuilder(256);GetClassName(hwnd,buf,buf.Capacity);return buf.ToString();
    }
    static string Title(Process p,IntPtr hwnd)
    {
        if(!Owned(p,hwnd))return "";
        var buf=new StringBuilder(1024);GetWindowText(hwnd,buf,buf.Capacity);return buf.ToString();
    }
    static string ControlText(Process p,IntPtr hwnd)
    {
        if(!Owned(p,hwnd))return "";
        // GetWindowText cannot read ordinary other-process child controls. The system
        // marshals WM_GETTEXT for standard controls; bound the wait and text length.
        var buf=new StringBuilder(1024);
        return SendMessageTimeout(hwnd,0x000D,new IntPtr(buf.Capacity),buf,2,150,out _)!=IntPtr.Zero?buf.ToString():"";
    }
    static string Normalize(string text)=>string.Join(" ",(text??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries));
    static bool MainClass(string name)=>name.StartsWith("WindowsForms10.Window.",StringComparison.Ordinal);
    static IntPtr Only(IntPtr[] matches)
    {
        if(matches.Length>1)throw new InvalidDataException("Ambiguous candidate-owned windows; no control pressed.");
        return matches.FirstOrDefault();
    }
    internal static IntPtr MainWindow(Process p)=>Only(Windows(p).Where(h=>IsWindowVisible(h)&&
        MainClass(Class(p,h))&&Title(p,h)==Caption&&
        (GetWindow(h,4)==IntPtr.Zero||Owned(p,GetWindow(h,4)))).ToArray());
    internal static IntPtr MigrationDialog(Process p)
    {
        var main=MainWindow(p);if(main==IntPtr.Zero)return IntPtr.Zero;
        // Full, exact app-specific message; only a visible enabled #32770 owned by
        // our known WinForms main. No generic Yes/OK matching and no OS consent.
        return Only(Windows(p).Where(h=>IsWindowVisible(h)&&IsWindowEnabled(h)&&Class(p,h)=="#32770"&&
            Title(p,h)==Caption&&GetWindow(h,4)==main&&Windows(p,h).Any(c=>
                Class(p,c)=="Static"&&Normalize(ControlText(p,c))==MigrationPrompt)).ToArray());
    }
    internal static void ConfirmCopy(Process p,IntPtr dialog)
    {
        if(MigrationDialog(p)!=dialog||dialog==IntPtr.Zero)throw new InvalidDataException("Expected migration dialog changed.");
        IntPtr yes=GetDlgItem(dialog,6);
        if(!Owned(p,yes)||Class(p,yes)!="Button"||!IsWindowVisible(yes)||!IsWindowEnabled(yes))
            throw new InvalidDataException("Wrong known IDYES confirmation control/process; no click.");
        if(!PostMessage(yes,0x00F5,IntPtr.Zero,IntPtr.Zero))
            throw new IOException("Could not accept exact internal migration confirmation.");
    }
    internal static bool PlayEnabled(Process p)
    {
        var main=MainWindow(p);if(main==IntPtr.Zero||!IsWindowEnabled(main))return false;
        return Only(Windows(p,main).Where(h=>IsWindowVisible(h)&&IsWindowEnabled(h)&&
            Class(p,h).StartsWith("WindowsForms10.BUTTON.",StringComparison.OrdinalIgnoreCase)&&ControlText(p,h)=="Играть").ToArray())!=IntPtr.Zero;
    }
    // Record the owned window census, including unexpected visible classes and
    // enablement, while preserving only fixed test/application phrases, not input.
    static string KnownText(string text)
    {
        var normalized=Normalize(text);
        if(normalized.Length==0)return "(empty)";
        if(normalized==MigrationPrompt)return "exact expected migration confirmation";
        if(new[]{"Streamer Life","Играть","Лаунчер уже открыт.","Эта папка недоступна или занята. Выбрать другую?",
            "Нет сборки","Проверяем выпуски…","Переносим файлы игры…","ИГРОВАЯ СБОРКА","ОБНОВЛЕНО",
            "Лаунчер v1.2.1","Да","Нет","&Yes","&No","Yes","No","OK"}.Contains(normalized))return normalized;
        if(normalized.StartsWith("Папка не выбрана.",StringComparison.Ordinal))return "folder selection cancelled";
        if(normalized.StartsWith("Установка остановлена.",StringComparison.Ordinal))return "folder not usable / stopped";
        if(normalized.StartsWith("Открывайте лаунчер из выбранной папки",StringComparison.Ordinal))return "unexpected redirected bootstrap";
        if(normalized.StartsWith("Установленная версия доступна офлайн.",StringComparison.Ordinal))return "installed offline";
        if(normalized.StartsWith("Сборка пока недоступна.",StringComparison.Ordinal))return "no offered build";
        if(normalized.StartsWith("GitHub недоступен.",StringComparison.Ordinal)||normalized.StartsWith("Сбой сервера GitHub",StringComparison.Ordinal))return "GitHub/offline error";
        return "(other text, "+normalized.Length+" chars)";
    }
    static string SafeClass(string value)=>new string(value.Where(c=>char.IsLetterOrDigit(c)||c=='.'||c=='_'||c=='#'||c=='-').Take(128).ToArray());
    internal static void Report(Process p,string evidence,string stage,string target,string oldRoot,int denied)
    {
        var lines=new List<string>{"Isolated candidate HWND evidence: "+stage,
            "Fixture old pointer="+File.Exists(Path.Combine(oldRoot,"current.json"))+
            "; adjacent owner="+File.Exists(Path.Combine(target,"LauncherData","owner.txt"))+
            "; adjacent live marker="+File.Exists(Path.Combine(target,"Game",".installed.json"))+
            "; denied proxy count="+denied};
        try
        {
            if(p==null)lines.Add("Candidate process could not be started.");
            else if(p.HasExited)lines.Add("Candidate exited: "+p.ExitCode);
            else
            {
                using(var self=Process.GetCurrentProcess())lines.Add("Candidate session="+p.SessionId+"; harness session="+self.SessionId);
                var windows=Windows(p);lines.Add("Owned top-level HWND count="+windows.Count);
                foreach(var hwnd in windows)
                {
                    if(!Owned(p,hwnd))continue;
                    lines.Add("owned window class="+SafeClass(Class(p,hwnd))+"; title="+KnownText(Title(p,hwnd))+
                        "; visible="+IsWindowVisible(hwnd)+"; enabled="+IsWindowEnabled(hwnd)+
                        "; ownerIsCandidate="+Owned(p,GetWindow(hwnd,4)));
                    if(!IsWindowVisible(hwnd))continue;
                    foreach(var child in Windows(p,hwnd))
                    {
                        var kind=Class(p,child);
                        if(kind=="Static"||kind=="Button"||kind.StartsWith("WindowsForms10.STATIC",StringComparison.OrdinalIgnoreCase)||
                            kind.StartsWith("WindowsForms10.BUTTON",StringComparison.OrdinalIgnoreCase))
                            lines.Add("  child class="+SafeClass(kind)+"; id="+GetDlgCtrlID(child)+
                                "; visible="+IsWindowVisible(child)+"; enabled="+IsWindowEnabled(child)+
                                "; text="+KnownText(ControlText(p,child)));
                    }
                }
            }
        }
        catch(Exception ex) when(ex is InvalidOperationException||ex is System.ComponentModel.Win32Exception)
        {lines.Add("Owned window query interrupted ("+ex.GetType().Name+")");}
        File.WriteAllLines(Path.Combine(evidence,"owned-window-"+stage+".txt"),lines);
    }
}

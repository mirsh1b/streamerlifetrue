using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;

// Only the exact launched CI candidate owns any clicked controls. No Windows
// security bar/button, generic Yes or system consent is accepted by this class.
internal static class OwnedSaveChoiceWindows
{
    const string Caption="Streamer Life";
    const string Prompt="Перенести сохранение карьеры Streamer Life True в папку игры? Исходные профили останутся на месте. «Нет» начнёт новый профиль.";
    delegate bool EnumProc(IntPtr hwnd,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc callback,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,EnumProc callback,IntPtr state);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,StringBuilder text,int max);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr hwnd,uint command);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr dialog,int id);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint message,IntPtr w,StringBuilder text,uint flags,uint milliseconds,out UIntPtr result);
    static bool Owned(Process p,IntPtr h){if(h==IntPtr.Zero)return false;GetWindowThreadProcessId(h,out uint id);return id==(uint)p.Id;}
    static List<IntPtr> Windows(Process p,IntPtr parent=default(IntPtr)){
        var result=new List<IntPtr>();
        EnumProc cb=(h,s)=>{if(Owned(p,h))result.Add(h);return true;};
        if(parent==IntPtr.Zero)EnumWindows(cb,IntPtr.Zero);else if(Owned(p,parent))EnumChildWindows(parent,cb,IntPtr.Zero);
        return result;
    }
    static string Class(Process p,IntPtr h){if(!Owned(p,h))return "";var b=new StringBuilder(256);GetClassName(h,b,b.Capacity);return b.ToString();}
    static string Title(Process p,IntPtr h){if(!Owned(p,h))return "";var b=new StringBuilder(1024);GetWindowText(h,b,b.Capacity);return b.ToString();}
    static string Control(Process p,IntPtr h){
        if(!Owned(p,h))return "";
        var b=new StringBuilder(1024);return SendMessageTimeout(h,0x000D,new IntPtr(b.Capacity),b,2,150,out _)!=IntPtr.Zero?b.ToString():"";
    }
    static string Normalize(string text)=>string.Join(" ",(text??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries));
    static IntPtr Only(IEnumerable<IntPtr> matches){var a=matches.ToArray();if(a.Length>1)throw new InvalidDataException("Ambiguous owned fixture UI; no click.");return a.FirstOrDefault();}
    static IntPtr MainWindow(Process p)=>Only(Windows(p).Where(h=>IsWindowVisible(h)&&
        Class(p,h).StartsWith("WindowsForms10.Window.",StringComparison.Ordinal)&&Title(p,h)==Caption&&
        (GetWindow(h,4)==IntPtr.Zero||Owned(p,GetWindow(h,4)))));
    static IntPtr Play(Process p){
        var m=MainWindow(p);if(m==IntPtr.Zero||!IsWindowEnabled(m))return IntPtr.Zero;
        return Only(Windows(p,m).Where(h=>IsWindowVisible(h)&&IsWindowEnabled(h)&&
            Class(p,h).StartsWith("WindowsForms10.BUTTON.",StringComparison.OrdinalIgnoreCase)&&Control(p,h)=="Играть"));
    }
    internal static bool PlayReady(Process p)=>Play(p)!=IntPtr.Zero;
    internal static void ClickPlay(Process p){
        IntPtr button=Play(p);
        if(button==IntPtr.Zero||!Owned(p,button)||!PostMessage(button,0x00F5,IntPtr.Zero,IntPtr.Zero))
            throw new IOException("Exact owned launcher Play button unavailable.");
    }
    internal static IntPtr ChoiceDialog(Process p){
        var m=MainWindow(p);if(m==IntPtr.Zero)return IntPtr.Zero;
        return Only(Windows(p).Where(h=>IsWindowVisible(h)&&IsWindowEnabled(h)&&Class(p,h)=="#32770"&&Title(p,h)==Caption&&GetWindow(h,4)==m&&
            Windows(p,h).Any(c=>Class(p,c)=="Static"&&Normalize(Control(p,c))==Prompt)));
    }
    internal static void Answer(Process p,IntPtr dialog,string choice){
        if(dialog==IntPtr.Zero||ChoiceDialog(p)!=dialog)throw new IOException("Exact owned fixture profile question unavailable.");
        int id=choice=="yes"?6:choice=="no"?7:choice=="cancel"?2:-1;
        IntPtr h=GetDlgItem(dialog,id);
        if(id<0||!Owned(p,h)||Class(p,h)!="Button"||!IsWindowVisible(h)||!IsWindowEnabled(h)||
           !PostMessage(h,0x00F5,IntPtr.Zero,IntPtr.Zero))throw new IOException("Requested exact app-owned choice unavailable.");
    }
    internal static bool OsWarningVisible(Process p)=>Windows(p).Any(h=>IsWindowVisible(h)&&Class(p,h)=="#32770"&&Title(p,h)=="Open File - Security Warning");
}

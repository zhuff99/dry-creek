# Runs a build where nobody can see or hear it: on its own hidden desktop, so it can't take the focus, and muted by the game's -homeCheck.
param([Parameter(Mandatory)][string]$Exe,[string]$Arguments = '',[int]$Seconds = 100)
if (-not ('Quiet' -as [type])) { Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class Quiet {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Startup {
        public int cb; public string reserved,desktop,title; public int x,y,w,h,cw,ch,fill,flags; public short show,cb2; public IntPtr r2,i,o,e; }
    [StructLayout(LayoutKind.Sequential)] struct Info { public IntPtr process,thread; public int pid,tid; }
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateDesktop(string n,IntPtr d,IntPtr m,int f,uint a,IntPtr s);
    [DllImport("user32")] static extern bool CloseDesktop(IntPtr d);
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string a,string c,IntPtr p,IntPtr t,bool h,int f,IntPtr e,string d,ref Startup s,out Info i);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(IntPtr h,out int c);
    [DllImport("kernel32")] static extern bool TerminateProcess(IntPtr h,int c);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    // The exit code, or -1 when it ran out of time.
    public static int Run(string exe,string args,int seconds) {
        string name="DryCreekTests"+System.Diagnostics.Process.GetCurrentProcess().Id;
        IntPtr desk=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0x10000000,IntPtr.Zero);
        if(desk==IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        try {
            var s=new Startup(); s.cb=Marshal.SizeOf(s); s.desktop=name; Info i;
            const int BelowNormalPriorityClass=0x4000, CreateNoWindow=0x08000000;
            if(!CreateProcess(null,"\""+exe+"\" "+args,IntPtr.Zero,IntPtr.Zero,false,BelowNormalPriorityClass|CreateNoWindow,IntPtr.Zero,null,ref s,out i)) throw new System.ComponentModel.Win32Exception();
            int code=-1;
            if(WaitForSingleObject(i.process,(uint)seconds*1000)==0) GetExitCodeProcess(i.process,out code); else TerminateProcess(i.process,1);
            CloseHandle(i.process); CloseHandle(i.thread); return code;
        } finally { CloseDesktop(desk); }
    }
}
'@ }
$code = [Quiet]::Run($Exe, $Arguments, $Seconds)
if ($code -eq -1) { 'TIMED OUT' }
exit $code

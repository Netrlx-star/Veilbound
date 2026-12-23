# Runs a program on a Windows desktop of its own that nobody sees: its window never shows up, isn't in the taskbar and
# can't take the keyboard, but it draws as always. Output and exit code are the program's.
#   powershell -ExecutionPolicy Bypass -File tests\run_hidden.ps1 <program> <arguments...>
Add-Type @'
using System; using System.ComponentModel; using System.Runtime.InteropServices;
public static class HiddenDesktop
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Startup { public int cb; public string reserved, desktop, title; public int x, y, w, h, cw, ch, fill, flags; public short show, cb2; public IntPtr r2, stdin, stdout, stderr; }
    [StructLayout(LayoutKind.Sequential)] struct Started { public IntPtr process, thread; public int pid, tid; }
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktopW(string name, IntPtr dev, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CreateProcessW(string app, System.Text.StringBuilder line, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref Startup s, out Started p);
    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
    [DllImport("kernel32.dll")] static extern bool SetHandleInformation(IntPtr h, int mask, int flags);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out int code);
    public static int Run(string line, string dir)
    {
        // The desktop is gone when the last program on it has ended
        if (CreateDesktopW("VeilboundTests", IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero) == IntPtr.Zero) throw new Win32Exception();
        var s = new Startup { desktop = "winsta0\\VeilboundTests", flags = 0x100, stdin = GetStdHandle(-10), stdout = GetStdHandle(-11), stderr = GetStdHandle(-12) };
        s.cb = Marshal.SizeOf(typeof(Startup));
        SetHandleInformation(s.stdout, 1, 1); SetHandleInformation(s.stderr, 1, 1);
        Started p;
        if (!CreateProcessW(null, new System.Text.StringBuilder(line), IntPtr.Zero, IntPtr.Zero, true, 0, IntPtr.Zero, dir, ref s, out p)) throw new Win32Exception();
        WaitForSingleObject(p.process, 0xFFFFFFFF);
        int code; GetExitCodeProcess(p.process, out code); return code;
    }
}
'@
$line = ($args | ForEach-Object { if ("$_" -match '\s') { '"' + $_ + '"' } else { "$_" } }) -join ' '
exit [HiddenDesktop]::Run($line, (Get-Location).ProviderPath)

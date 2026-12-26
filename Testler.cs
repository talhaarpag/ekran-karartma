// Gerçek EkranKarartma.exe'yi çalıştırır, gerçek tuş olayları gönderir ve beyaz bir test
// penceresinin ekrandaki rengini ölçer. Ekran birkaç kez en çok 2-3 saniye kararır.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Testler
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr x);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    delegate bool EP(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EP p, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }

    static string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EkranKarartma.exe");
    static Form pencere; static Process p; static int hata;

    static void Bekle(int ms) { var s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(10); } }
    static int Renk()
    {
        using (var b = new Bitmap(1, 1)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(pencere.Left + 60, pencere.Top + 60, 0, 0, b.Size); return b.GetPixel(0, 0).G; }
    }
    static void Tus(Keys k)
    {
        uint ext = k == Keys.Back ? 0u : 1u;
        keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(0x12, 0, 0, UIntPtr.Zero);
        keybd_event((byte)k, 0, ext, UIntPtr.Zero); keybd_event((byte)k, 0, ext | 2, UIntPtr.Zero);
        keybd_event(0x12, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero);
        Bekle(500);
    }
    static void Kontrol(string ad, bool ok, string ek) { if (!ok) hata++; Console.WriteLine("{0}  {1}  ({2})", ok ? "GECTI" : "KALDI", ad, ek); }
    static void RenkKontrol(string ad, int bek) { int r = Renk(); Kontrol(ad, Math.Abs(r - bek) <= 3, "beyaz piksel=" + r + ", beklenen=" + bek); }
    static void Basla(string arg) { p = Process.Start(exe, "--sessiz " + arg); Bekle(1300); }
    static void Oldur() { if (p != null && !p.HasExited) { p.Kill(); p.WaitForExit(3000); } Bekle(400); }

    [STAThread]
    static int Main()
    {
        SetProcessDPIAware();
        if (Process.GetProcessesByName("EkranKarartma").Length > 0) { Console.WriteLine("Once calisan EkranKarartma'yi kapatin."); return 2; }
        pencere = new Form { FormBorderStyle = FormBorderStyle.None, BackColor = Color.White, TopMost = true, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(40, 40, 120, 120) };
        pencere.Show(); Bekle(400);
        // Test takılsa bile ekran karanlıkta kalmasın.
        var bekci = new Thread(() => { Thread.Sleep(55000); try { if (p != null && !p.HasExited) p.Kill(); } catch { } Environment.Exit(3); }) { IsBackground = true }; bekci.Start();
        try
        {
            RenkKontrol("Uygulama yokken normal", 255);
            Basla(""); RenkKontrol("Acilista normal", 255);
            Tus(Keys.End); RenkKontrol("Ctrl+Alt+End ile %0", 0);
            Tus(Keys.Home); RenkKontrol("Ctrl+Alt+Home ile geri donus", 255);
            Tus(Keys.End); RenkKontrol("Yeniden %0", 0);
            Tus(Keys.Back); RenkKontrol("Ctrl+Alt+Backspace ile geri donus", 255);
            Tus(Keys.Down); Tus(Keys.Down); Tus(Keys.Down); RenkKontrol("Uc kez Ctrl+Alt+Asagi = %70", 178);
            Tus(Keys.Up); RenkKontrol("Ctrl+Alt+Yukari = %80", 204);
            Tus(Keys.Home);

            var ikinci = Process.Start(exe); bool cikti = ikinci.WaitForExit(3000); Bekle(500);
            IntPtr panel = FindWindow(null, "Ekran Karartma");
            Kontrol("Ikinci kopya acilmaz, paneli gosterir", cikti && IsWindowVisible(panel), "panel gorunur=" + IsWindowVisible(panel));
            RECT r; GetWindowRect(panel, out r);
            using (var b = new Bitmap(r.r - r.l, r.b - r.t)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.l, r.t, 0, 0, b.Size); b.Save(Path.Combine(Path.GetTempPath(), "ekran-karartma-panel.png")); }
            IntPtr tb = IntPtr.Zero;
            EnumChildWindows(panel, (h, l) => { var s = new StringBuilder(128); GetClassName(h, s, 128); if (s.ToString().Contains("trackbar")) tb = h; return true; }, IntPtr.Zero);
            PostMessage(tb, 0x100, (IntPtr)(int)Keys.Home, IntPtr.Zero); Bekle(500); RenkKontrol("Kaydirici en solda = %0", 0);
            PostMessage(tb, 0x100, (IntPtr)(int)Keys.End, IntPtr.Zero); Bekle(500); RenkKontrol("Kaydirici en sagda = %100", 255);

            Tus(Keys.End); RenkKontrol("Cikistan once %0", 0);
            Process.Start(exe, "--kapat"); bool kapandi = p.WaitForExit(3000); Bekle(400);
            Kontrol("Normal cikis", kapandi, "surec bitti=" + kapandi); RenkKontrol("Cikinca ekran normal", 255);

            Basla(""); Tus(Keys.End); RenkKontrol("Zorla sonlandirmadan once %0", 0);
            Oldur(); RenkKontrol("Zorla sonlandirinca ekran normal", 255);

            Basla("--test-hata"); RenkKontrol("Cokmeden once %0", 0);
            bool coktu = p.WaitForExit(5000); Bekle(400); Kontrol("Yakalanmayan hatada surec biter", coktu, "bitti=" + coktu); RenkKontrol("Cokunce ekran normal", 255); Oldur();

            Basla("--test-don"); RenkKontrol("Arayuz donmusken %0", 0);
            Tus(Keys.Home); bool bitti = p.WaitForExit(3000); Bekle(400);
            Kontrol("Donmus arayuzde kisayol sureci sonlandirir", bitti, "bitti=" + bitti); RenkKontrol("Donma sonrasi ekran normal", 255); Oldur();

            RegisterHotKey(IntPtr.Zero, 1, 3, (uint)Keys.Home); RegisterHotKey(IntPtr.Zero, 2, 3, (uint)Keys.Back);
            Basla(""); Tus(Keys.End); RenkKontrol("Geri donus kisayollari alinamazsa taban %20", 51);
            Oldur(); UnregisterHotKey(IntPtr.Zero, 1); UnregisterHotKey(IntPtr.Zero, 2);
            RenkKontrol("Sonda ekran normal", 255);
        }
        finally { Oldur(); }
        Console.WriteLine(hata == 0 ? "TUM TESTLER GECTI" : hata + " TEST KALDI");
        return hata == 0 ? 0 : 1;
    }
}

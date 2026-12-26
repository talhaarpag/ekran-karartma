// Ekran Karartma: tepside duran, ekranı %0'a (tam siyah görüntü) kadar karartan küçük uygulama.
// Yöntem: Windows Magnification API'sinin tam ekran renk matrisi. Tüm monitörleri etkiler;
// süreç herhangi bir nedenle sonlanınca Windows etkiyi kendisi kaldırır.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Ekran Karartma")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Native
{
    [DllImport("Magnification.dll")] public static extern bool MagInitialize();
    [DllImport("Magnification.dll")] public static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] public static extern bool MagSetFullscreenColorEffect(float[] m);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
}

/// Renk matrisini uygular. Yalnızca arayüz iş parçacığından çağrılır.
static class Karartici
{
    static bool acik;

    public static bool Uygula(int yuzde)
    {
        if (yuzde >= 100)
        {
            // %100'de hiçbir etki bırakma: oyun ve videolara ek yük binmesin.
            if (acik) { Native.MagSetFullscreenColorEffect(Matris(1f)); Native.MagUninitialize(); acik = false; }
            return true;
        }
        if (!acik) acik = Native.MagInitialize();
        return acik && Native.MagSetFullscreenColorEffect(Matris(yuzde / 100f));
    }

    static float[] Matris(float k)
    {
        var m = new float[25];
        m[0] = m[6] = m[12] = k;
        m[18] = m[24] = 1f;
        return m;
    }
}

/// Kısayolları arayüzden ayrı bir iş parçacığında dinler; arayüz donsa bile kurtarma çalışır.
class Kisayollar
{
    const uint CTRL_ALT = 0x0002 | 0x0001, TEKRARSIZ = 0x4000, WM_HOTKEY = 0x0312;
    const int KURTAR1 = 1, KURTAR2 = 2, KARANLIK = 3, AZALT = 4, ARTIR = 5;
    readonly ManualResetEvent hazir = new ManualResetEvent(false);
    readonly TepsiUygulamasi app;
    public bool Home, Geri, End, Asagi, Yukari;

    public bool KurtarmaVar { get { return Home || Geri; } }
    public string KurtarmaMetni
    {
        get { return Home && Geri ? "Ctrl+Alt+Home veya Ctrl+Alt+Backspace" : Home ? "Ctrl+Alt+Home" : Geri ? "Ctrl+Alt+Backspace" : "yok"; }
    }

    public Kisayollar(TepsiUygulamasi a)
    {
        app = a;
        var t = new Thread(Dongu) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        t.Start();
        hazir.WaitOne();
    }

    void Dongu()
    {
        Home = Native.RegisterHotKey(IntPtr.Zero, KURTAR1, CTRL_ALT | TEKRARSIZ, (uint)Keys.Home);
        Geri = Native.RegisterHotKey(IntPtr.Zero, KURTAR2, CTRL_ALT | TEKRARSIZ, (uint)Keys.Back);
        End = Native.RegisterHotKey(IntPtr.Zero, KARANLIK, CTRL_ALT | TEKRARSIZ, (uint)Keys.End);
        Asagi = Native.RegisterHotKey(IntPtr.Zero, AZALT, CTRL_ALT, (uint)Keys.Down);
        Yukari = Native.RegisterHotKey(IntPtr.Zero, ARTIR, CTRL_ALT, (uint)Keys.Up);
        hazir.Set();
        Native.MSG m;
        while (Native.GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
        {
            if (m.message != WM_HOTKEY) continue;
            switch ((int)m.wParam)
            {
                case KURTAR1:
                case KURTAR2: Kurtar(); break;
                case KARANLIK: app.Gonder(() => app.Ayarla(0)); break;
                case AZALT: app.Gonder(() => app.Ayarla(app.Seviye - 10)); break;
                case ARTIR: app.Gonder(() => app.Ayarla(app.Seviye + 10)); break;
            }
        }
    }

    void Kurtar()
    {
        var tamam = new ManualResetEvent(false);
        app.Gonder(() => { if (app.Ayarla(100)) tamam.Set(); });
        // Arayüz 1 saniyede yanıt vermezse süreci sonlandır: Windows ekranı kendisi normale döndürür.
        if (!tamam.WaitOne(1000)) Process.GetCurrentProcess().Kill();
    }
}

class Panel1 : Form
{
    readonly TrackBar kaydirici;
    readonly Label yuzde;
    readonly TepsiUygulamasi app;
    bool guncelleniyor;
    public DateTime KapanmaZamani = DateTime.MinValue;

    public Panel1(TepsiUygulamasi a, string kurtarma, int enAz)
    {
        app = a;
        float o; using (var g = CreateGraphics()) o = g.DpiX / 96f;
        Func<int, int> s = v => (int)Math.Round(v * o);
        Text = "Ekran Karartma";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false; TopMost = true; KeyPreview = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(32, 32, 32); ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.75f);
        ClientSize = new Size(s(340), s(158));

        Controls.Add(new Label { Text = "Ekran parlaklığı", Location = new Point(s(16), s(16)), AutoSize = true });
        yuzde = new Label { Location = new Point(s(224), s(8)), Size = new Size(s(100), s(32)), TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI Semibold", 15f) };
        Controls.Add(yuzde);
        kaydirici = new TrackBar { AutoSize = false, Minimum = enAz, Maximum = 100, SmallChange = 1, LargeChange = 10, TickStyle = TickStyle.None, Location = new Point(s(8), s(46)), Size = new Size(s(324), s(34)), AccessibleName = "Ekran parlaklığı" };
        kaydirici.ValueChanged += delegate { if (!guncelleniyor) app.Ayarla(kaydirici.Value); };
        Controls.Add(kaydirici);
        Controls.Add(new Label
        {
            Text = enAz == 0 ? "Ekranı geri getir:\r\n" + kurtarma : "Geri dönüş kısayolları başka bir programda.\r\nGüvenlik için en az %" + enAz + " seçilebilir.",
            Location = new Point(s(16), s(94)), Size = new Size(s(308), s(50)), ForeColor = Color.FromArgb(200, 200, 200)
        });
    }

    public void Goster(int seviye)
    {
        guncelleniyor = true;
        kaydirici.Value = Math.Max(kaydirici.Minimum, Math.Min(100, seviye));
        yuzde.Text = "%" + seviye;
        guncelleniyor = false;
    }

    public void Ac()
    {
        var alan = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(alan.Right - Width - 12, alan.Bottom - Height - 12);
        Show(); Native.SetForegroundWindow(Handle); kaydirici.Focus();
    }

    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); KapanmaZamani = DateTime.UtcNow; Hide(); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Hide(); }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } base.OnFormClosing(e); }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var p = new Pen(Color.FromArgb(80, 80, 80))) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
}

class TepsiUygulamasi : ApplicationContext
{
    readonly NotifyIcon tepsi = new NotifyIcon();
    readonly Control kopru = new Control();
    readonly Panel1 panel;
    readonly int enAz;
    bool kilitli;
    public int Seviye = 100;

    public TepsiUygulamasi(EventWaitHandle goster, EventWaitHandle kapat, bool sessiz)
    {
        kopru.CreateControl(); var h = kopru.Handle;
        var kisayol = new Kisayollar(this);
        // Geri dönüş kısayolu alınamadıysa ekranın görünmez olmasına izin verme.
        enAz = kisayol.KurtarmaVar ? 0 : 20;
        panel = new Panel1(this, kisayol.KurtarmaMetni, enAz);
        var ph = panel.Handle;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Parlaklığı ayarla…", null, delegate { panel.Ac(); });
        menu.Items.Add(new ToolStripSeparator());
        foreach (int y in new[] { 100, 75, 50, 25, 10, 0 })
        {
            int d = y; if (d < enAz) continue;
            var oge = new ToolStripMenuItem("%" + d + (d == 100 ? " (normal)" : d == 0 ? " (karanlık)" : ""), null, delegate { Ayarla(d); });
            if (d == 100 && kisayol.Home) oge.ShortcutKeyDisplayString = "Ctrl+Alt+Home";
            if (d == 0 && kisayol.End) oge.ShortcutKeyDisplayString = "Ctrl+Alt+End";
            menu.Items.Add(oge);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Çıkış", null, delegate { Cik(); });

        tepsi.ContextMenuStrip = menu;
        tepsi.MouseClick += (s, e) =>
        {
            // Simgeye tıklamak açık paneli önce kapatır; hemen yeniden açma.
            if (e.Button == MouseButtons.Left && (DateTime.UtcNow - panel.KapanmaZamani).TotalMilliseconds > 300) panel.Ac();
        };
        Ayarla(100);
        tepsi.Visible = true;
        if (!sessiz)
            tepsi.ShowBalloonTip(8000, "Ekran Karartma çalışıyor",
                enAz == 0 ? "Ekranı geri getirmek için: " + kisayol.KurtarmaMetni : "Geri dönüş kısayolu alınamadı; parlaklık en az %20 olacak.", ToolTipIcon.Info);

        SystemEvents.DisplaySettingsChanged += delegate { Gonder(Yenile); };
        SystemEvents.PowerModeChanged += (s, e) => { if (e.Mode == PowerModes.Resume) Gonder(Yenile); };
        // Kilit ekranında kısayollar çalışmaz: kilitliyken normale dön, açılınca eski seviyeyi uygula.
        SystemEvents.SessionSwitch += (s, e) =>
        {
            if (e.Reason == SessionSwitchReason.SessionLock) Gonder(() => { kilitli = true; Yenile(); });
            else if (e.Reason == SessionSwitchReason.SessionUnlock) Gonder(() => { kilitli = false; Yenile(); });
        };

        var t = new Thread(() =>
        {
            var olaylar = new WaitHandle[] { goster, kapat };
            while (true) { if (WaitHandle.WaitAny(olaylar) == 0) Gonder(panel.Ac); else { Gonder(Cik); return; } }
        }) { IsBackground = true };
        t.Start();
    }

    public void Gonder(Action a) { try { kopru.BeginInvoke(a); } catch (InvalidOperationException) { } }

    void Yenile() { Karartici.Uygula(kilitli ? 100 : Seviye); }

    public bool Ayarla(int y)
    {
        y = Math.Max(enAz, Math.Min(100, y));
        bool oldu = Karartici.Uygula(kilitli ? 100 : y);
        if (!oldu)
        {
            Karartici.Uygula(100); y = 100;
            tepsi.ShowBalloonTip(5000, "Ekran karartılamadı", "Windows karartma isteğini reddetti. Büyüteç veya renk filtresi açıksa kapatıp yeniden deneyin.", ToolTipIcon.Warning);
        }
        Seviye = y;
        panel.Goster(y);
        tepsi.Text = "Ekran parlaklığı: %" + y;
        var eski = tepsi.Icon; tepsi.Icon = Simge(y);
        if (eski != null) { Native.DestroyIcon(eski.Handle); eski.Dispose(); }
        return oldu;
    }

    static Icon Simge(int y)
    {
        using (var b = new Bitmap(32, 32))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.DimGray, 2, 2, 28, 28);
                if (y > 0) using (var f = new SolidBrush(Color.FromArgb(255, 200, 60))) g.FillPie(f, 2, 2, 28, 28, -90, 360 * y / 100f);
                using (var p = new Pen(Color.White, 2)) g.DrawEllipse(p, 2, 2, 28, 28);
            }
            return Icon.FromHandle(b.GetHicon());
        }
    }

    void Cik() { Karartici.Uygula(100); tepsi.Visible = false; ExitThread(); }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Native.SetProcessDPIAware();
        // Beklenmeyen hatada hata penceresiyle askıda kalma; hemen sonlan ki ekran geri gelsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        AppDomain.CurrentDomain.UnhandledException += delegate { Process.GetCurrentProcess().Kill(); };

        bool ilk;
        using (var goster = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\EkranKarartma.Goster"))
        using (var kapat = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\EkranKarartma.Kapat"))
        using (var tek = new Mutex(true, @"Local\EkranKarartma.Tek", out ilk))
        {
            bool kapatIstendi = Array.IndexOf(args, "--kapat") >= 0;
            if (!ilk) { (kapatIstendi ? kapat : goster).Set(); return; }
            if (kapatIstendi) return;
            Application.EnableVisualStyles();
            var app = new TepsiUygulamasi(goster, kapat, Array.IndexOf(args, "--sessiz") >= 0);
            // Yalnızca Testler.cs kullanır: ekran karanlıkken donma ve çökme benzetimi.
            if (Array.IndexOf(args, "--test-don") >= 0) app.Gonder(() => { app.Ayarla(0); Thread.Sleep(15000); });
            if (Array.IndexOf(args, "--test-hata") >= 0) app.Gonder(() => { app.Ayarla(0); Thread.Sleep(1500); throw new Exception("test"); });
            Application.Run(app);
            GC.KeepAlive(tek);
        }
    }
}

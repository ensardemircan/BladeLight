using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Blade Light")]
[assembly: AssemblyProduct("Blade Light")]
[assembly: AssemblyDescription("Blade Plus KB-R28 klavye aydınlatma kontrolü")]
[assembly: AssemblyVersion("5.2.0.0")]

internal sealed class BladePlusIsik : Form
{
    private static readonly Color Surface = Color.FromArgb(19, 20, 21);
    internal static readonly Color Panel = Color.FromArgb(27, 28, 30);
    private static readonly Color Stroke = Color.FromArgb(57, 59, 62);
    private static readonly Color Field = Color.FromArgb(37, 39, 41);
    private static readonly Color Selected = Color.FromArgb(77, 65, 50);
    private static readonly Color Ink = Color.FromArgb(246, 244, 239);
    private static readonly Color Muted = Color.FromArgb(173, 177, 179);
    private static readonly Color Accent = Color.FromArgb(235, 204, 163);
    private static readonly Color Connected = Color.FromArgb(146, 209, 170);
    private static readonly Color Warning = Color.FromArgb(255, 168, 166);
    internal static readonly string InterfaceTypeface = ResolveTypeface("Segoe UI Variable Text", "Segoe UI");
    private static readonly string LabelTypeface = ResolveTypeface("Segoe UI Variable Text Semibold", "Segoe UI Semibold");
    private static readonly string DisplayTypeface = ResolveTypeface("Bahnschrift SemiBold", LabelTypeface);

    // The indexes are the mode IDs from the USB captures.
    private static readonly string[] EffectNames =
    {
        "Sabit ışık", "M profili", "Nefes", "Tuşa tepki",
        "Neon akışı", "Işık izi", "Işık dalgası", "Damla dalgası",
        "Parlak nokta", "Işık geçişi", "Sönen iz", "Işık halkaları",
        "Renk geçişi", "Kayan ışık", "Dönen dalga", "Kıvrımlı akış",
        "Yıldızlar", "Yılan", "Çapraz geçiş", "Sinüs dalgası"
    };

    private static readonly string[] SpeedNames = { "Yavaş", "Orta", "Hızlı" };
    private readonly ComboBox effects = new EffectPicker();
    private readonly BladeBrightnessSlider brightness = new BladeBrightnessSlider(BladeHidModeControl.MaxBrightness);
    private readonly Label brightnessText = new Label();
    private readonly Label device = new Label();
    private readonly Label status = new Label();
    private readonly Label previewHint = new Label();
    private readonly Label speedHint = new Label();
    private readonly Button scan = new Button();
    private readonly Button fullBrightness = new Button();
    private readonly Button[] speedButtons = new Button[3];
    private readonly BladeKeyboardPreview preview = new BladeKeyboardPreview();
    private readonly Timer animation = new Timer { Interval = 16 };
    private readonly Timer applyDelay = new Timer { Interval = 110 };
    private readonly Func<bool> detectKeyboard;
    private readonly Action<int, int, int, int> sendLighting;
    private int? brightnessOverride;
    private int speed = 2;
    private bool connected;
    private bool pending;
    private bool sending;
    private bool retryAfterScan;

    private Effect CurrentEffect { get { return (Effect)effects.SelectedItem; } }

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 2 && args[0] == "--reports")
        {
            WriteReports(args[1]);
            return;
        }
        if (args.Length == 2 && args[0] == "--check")
        {
            RunCheck(args[1]);
            return;
        }
        using (var window = new BladePlusIsik(BladeHidModeControl.Detect, BladeHidModeControl.Apply))
            Application.Run(window);
    }

    private BladePlusIsik(Func<bool> detectKeyboard, Action<int, int, int, int> sendLighting)
    {
        this.detectKeyboard = detectKeyboard;
        this.sendLighting = sendLighting;

        Text = "Blade Light";
        using (var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            if (appIcon != null) Icon = (Icon)appIcon.Clone();
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 592);
        MinimumSize = new Size(914, 565);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font(InterfaceTypeface, 10);
        BackColor = Surface;
        ForeColor = Ink;

        var layout = new TableLayoutPanel {
            Dock = DockStyle.Fill, Padding = new Padding(26, 14, 26, 8),
            ColumnCount = 1, RowCount = 4
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 77));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 151));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        Controls.Add(layout);

        layout.Controls.Add(MakeHeader(), 0, 0);
        layout.Controls.Add(MakePreviewCard(), 0, 1);

        var controlPanel = MakeCard(1068);
        controlPanel.Margin = new Padding(0, 12, 0, 0);
        controlPanel.Padding = new Padding(1);
        var controls = new TableLayoutPanel {
            Dock = DockStyle.Fill, Margin = Padding.Empty,
            ColumnCount = 3, RowCount = 1
        };
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29));
        controls.Controls.Add(MakeEffectCard(), 0, 0);
        controls.Controls.Add(MakeBrightnessCard(), 1, 0);
        controls.Controls.Add(MakeSpeedCard(), 2, 0);
        controlPanel.Controls.Add(controls);
        layout.Controls.Add(controlPanel, 0, 2);

        status.Dock = DockStyle.Fill;
        status.Margin = new Padding(0, 6, 0, 0);
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Font = new Font(InterfaceTypeface, 9);
        status.ForeColor = Muted;
        layout.Controls.Add(status, 0, 3);

        effects.SelectedIndex = 0;
        effects.SelectedIndexChanged += (sender, args) => SettingsChanged(false);
        effects.SelectionChangeCommitted += (sender, args) => SettingsChanged(false);
        brightness.UserChanged += (sender, args) =>
        {
            brightnessOverride = brightness.Value;
            SettingsChanged(false);
        };
        fullBrightness.Click += (sender, args) =>
        {
            brightnessOverride = BladeHidModeControl.MaxBrightness;
            SettingsChanged(true);
        };
        scan.Click += (sender, args) => ScanKeyboard();
        applyDelay.Tick += (sender, args) =>
        {
            applyDelay.Stop();
            ApplyPending();
        };
        animation.Tick += (sender, args) =>
        {
            if (preview.ShowsAnimation && preview.Brightness > 0 &&
                WindowState != FormWindowState.Minimized) preview.Invalidate();
        };
        Shown += (sender, args) => { ScanKeyboard(); animation.Start(); };
        FormClosed += (sender, args) => { animation.Dispose(); applyDelay.Dispose(); };
        RefreshSettings();
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        int darkMode = 1;
        const int useImmersiveDarkMode = 20;
        const int captionColor = 35;
        const int textColor = 36;
        DwmSetWindowAttribute(Handle, useImmersiveDarkMode, ref darkMode, sizeof(int));
        int background = ColorTranslator.ToWin32(Surface);
        int foreground = ColorTranslator.ToWin32(Ink);
        DwmSetWindowAttribute(Handle, captionColor, ref background, sizeof(int));
        DwmSetWindowAttribute(Handle, textColor, ref foreground, sizeof(int));
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private Control MakeHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Width = 1068 };
        var title = AddLabel(header, "Blade Light", 28, Ink, 0, 0, 310, 46, true);
        title.Font = new Font(DisplayTypeface, 28);
        AddLabel(header, "Blade Plus  /  KB-R28", 10, Muted, 2, 43, 275, 22);

        StyleButton(scan, "USB tara");
        scan.Font = new Font(InterfaceTypeface, 9);
        scan.SetBounds(header.Width - 92, 20, 92, 30);
        scan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.Controls.Add(scan);
        device.SetBounds(header.Width - 315, 18, 207, 33);
        device.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        device.TextAlign = ContentAlignment.MiddleRight;
        device.ForeColor = Muted;
        device.Text = "USB taranıyor…";
        header.Controls.Add(device);
        return header;
    }

    private Control MakePreviewCard()
    {
        var card = MakeCard(1068);
        AddLabel(card, "Klavye önizlemesi", 10, Muted, 19, 9, 208, 26, true);
        previewHint.SetBounds(224, 11, 824, 22);
        previewHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        previewHint.TextAlign = ContentAlignment.MiddleRight;
        previewHint.Font = new Font(InterfaceTypeface, 9);
        card.Controls.Add(previewHint);
        preview.SetBounds(12, 34, 1044, 250);
        preview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        card.Controls.Add(preview);
        return card;
    }

    private Control MakeEffectCard()
    {
        var card = MakeControlGroup(384, true);
        AddLabel(card, "Efekt", 11, Ink, 18, 10, 165, 25, true);
        effects.SetBounds(18, 43, 348, 32);
        effects.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        effects.DropDownStyle = ComboBoxStyle.DropDownList;
        effects.FlatStyle = FlatStyle.Flat;
        effects.DrawMode = DrawMode.OwnerDrawFixed;
        effects.ItemHeight = 26;
        effects.MaxDropDownItems = 12;
        effects.BackColor = Field;
        effects.ForeColor = Ink;
        effects.AccessibleName = "Klavye aydınlatma efekti";
        effects.DrawItem += DrawEffectItem;

        for (int id = 0; id < EffectNames.Length; id++)
        {
            if (id == 1) continue;
            var effect = new Effect(EffectNames[id], id, 0);
            if (id == 11) effects.Items.Insert(1, effect);
            else effects.Items.Add(effect);
        }
        for (int profile = 0; profile < 3; profile++)
            effects.Items.Add(new Effect("M" + (profile + 1) + " · Kayıtlı profil", 1, profile));

        card.Controls.Add(effects);
        return card;
    }

    private Control MakeBrightnessCard()
    {
        var card = MakeControlGroup(373, true);
        AddLabel(card, "Parlaklık", 11, Ink, 18, 10, 122, 25, true);
        brightnessText.SetBounds(206, 10, 149, 25);
        brightnessText.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        brightnessText.ForeColor = Ink;
        brightnessText.Font = new Font(DisplayTypeface, 11);
        brightnessText.TextAlign = ContentAlignment.MiddleRight;
        card.Controls.Add(brightnessText);
        brightness.SetBounds(18, 41, 337, 38);
        brightness.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        card.Controls.Add(brightness);

        StyleButton(fullBrightness, "En parlak");
        fullBrightness.SetBounds(18, 87, 112, 32);
        fullBrightness.Font = new Font(LabelTypeface, 9);
        fullBrightness.BackColor = Field;
        fullBrightness.ForeColor = Accent;
        card.Controls.Add(fullBrightness);
        return card;
    }

    private Control MakeSpeedCard()
    {
        var card = MakeControlGroup(309, false);
        AddLabel(card, "Hız", 11, Ink, 18, 10, 110, 25, true);
        var speedControls = new TableLayoutPanel {
            ColumnCount = 3, RowCount = 1, Margin = Padding.Empty
        };
        speedControls.SetBounds(18, 43, 273, 33);
        speedControls.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        for (int index = 0; index < SpeedNames.Length; index++)
        {
            int pace = index;
            var button = new SpeedButton();
            StyleButton(button, SpeedNames[index]);
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(0, 0, index < 2 ? 5 : 0, 0);
            button.Click += (sender, args) => { speed = pace; SettingsChanged(true); };
            speedControls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            speedControls.Controls.Add(button, index, 0);
            speedButtons[index] = button;
        }
        card.Controls.Add(speedControls);
        speedHint.SetBounds(18, 87, 273, 26);
        speedHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        speedHint.Font = new Font(InterfaceTypeface, 9);
        speedHint.ForeColor = Muted;
        speedHint.TextAlign = ContentAlignment.MiddleLeft;
        card.Controls.Add(speedHint);
        return card;
    }

    private static Panel MakeCard(int width)
    {
        var card = new Panel {
            Dock = DockStyle.Fill, BackColor = Panel, Margin = Padding.Empty,
            Size = new Size(width, 298)
        };
        card.Paint += (sender, args) =>
        {
            using (var pen = new Pen(Stroke))
                args.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        return card;
    }

    private static Panel MakeControlGroup(int width, bool divider)
    {
        var group = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Width = width };
        if (divider)
            group.Paint += (sender, args) =>
            {
                using (var pen = new Pen(Stroke))
                    args.Graphics.DrawLine(pen, group.Width - 1, 13, group.Width - 1, group.Height - 14);
            };
        return group;
    }

    private static string ResolveTypeface(string preferred, string fallback)
    {
        using (var font = new Font(preferred, 10))
            return font.Name.Equals(preferred, StringComparison.OrdinalIgnoreCase) ? preferred : fallback;
    }

    private static Label AddLabel(Control parent, string text, float size, Color color,
        int x, int y, int width, int height, bool strong = false)
    {
        var label = new Label {
            Text = text, ForeColor = color,
            Font = new Font(strong ? LabelTypeface : InterfaceTypeface, size),
            TextAlign = ContentAlignment.MiddleLeft
        };
        label.SetBounds(x, y, width, height);
        parent.Controls.Add(label);
        return label;
    }

    private static void StyleButton(Button button, string text)
    {
        button.Text = text;
        button.BackColor = Field;
        button.ForeColor = Ink;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Stroke;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 52, 55);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(60, 61, 63);
        button.UseVisualStyleBackColor = false;
        button.Cursor = Cursors.Hand;
    }

    private void DrawEffectItem(object sender, DrawItemEventArgs args)
    {
        bool selected = (args.State & DrawItemState.Selected) != 0;
        bool field = (args.State & DrawItemState.ComboBoxEdit) != 0;
        using (var brush = new SolidBrush(selected && !field ? Selected : effects.BackColor))
            args.Graphics.FillRectangle(brush, args.Bounds);
        if (args.Index < 0) return;
        var textArea = Rectangle.Inflate(args.Bounds, -8, 0);
        TextRenderer.DrawText(args.Graphics, effects.Items[args.Index].ToString(), effects.Font, textArea, Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (!field) args.DrawFocusRectangle();
    }

    private static int CapturedBrightness(int mode) { return mode == 3 ? 3 : 5; }
    private static int CapturedSpeed(int mode) { return mode > 1 ? 2 : 0; }

    private void RefreshSettings()
    {
        Effect effect = CurrentEffect;
        brightness.Value = brightnessOverride ?? CapturedBrightness(effect.Mode);
        brightnessText.Text = brightness.Value == 0 ? "Kapalı" : brightness.Value + " / 13";
        for (int i = 0; i < speedButtons.Length; i++)
        {
            var button = speedButtons[i];
            bool active = effect.Mode > 1 && i == speed;
            button.Enabled = effect.Mode > 1;
            button.BackColor = active ? Selected : Field;
            button.ForeColor = active ? Accent : Ink;
        }
        speedHint.Text = effect.Mode > 1 ? "" : "Bu modda hız ayarı yok.";
        preview.SetEffect(effect.Mode, brightness.Value, speed);
        previewHint.ForeColor = effect.Mode > 1 ? Accent : Muted;
        switch (effect.Mode)
        {
            case 0: previewHint.Text = ""; break;
            case 1: previewHint.Text = "M" + (effect.Profile + 1) + " deseni klavyede saklanır."; break;
            case 3: previewHint.Text = "Tahmini önizleme · Denemek için tuşa tıkla"; break;
            default: previewHint.Text = "Tahmini önizleme"; break;
        }
    }

    private void SettingsChanged(bool immediate)
    {
        RefreshSettings();
        pending = true;
        retryAfterScan = false;
        applyDelay.Stop();
        if (!connected)
        {
            SetStatus("Ayar bekliyor. Klavyeyi bağlayıp USB tara düğmesine bas.", Muted);
            return;
        }
        SetStatus("Ayarlar uygulanıyor…", Muted);
        if (immediate) ApplyPending();
        else applyDelay.Start();
    }

    private void ScanKeyboard()
    {
        try
        {
            connected = detectKeyboard();
            device.Text = connected ? "●  Klavye bağlı" : "○  Klavye bulunamadı";
            device.ForeColor = connected ? Connected : Muted;
            if (!connected) { SetStatus("Blade Plus USB bağlantısını kontrol et.", Muted); return; }
            if (retryAfterScan) pending = true;
            if (pending) ApplyPending();
            else if (!sending) SetStatus("Ayar değişiklikleri otomatik uygulanır.", Muted);
        }
        catch (Exception error)
        {
            connected = false;
            device.Text = "○  USB taranamadı";
            device.ForeColor = Warning;
            SetStatus(error.Message, Warning);
        }
    }

    private async void ApplyPending()
    {
        if (sending || !connected || !pending) return;
        sending = true;
        try
        {
            while (!IsDisposed && pending && connected && !applyDelay.Enabled)
            {
                pending = false;
                Effect effect = CurrentEffect;
                int level = brightness.Value;
                int pace = effect.Mode > 1 ? speed : 0;
                SetStatus("Ayarlar uygulanıyor…", Muted);
                try
                {
                    await Task.Run(() => sendLighting(effect.Mode, level, pace, effect.Profile));
                    retryAfterScan = false;
                    if (!IsDisposed && !pending)
                        SetStatus(effect.Name + " gönderildi · " + (level == 0 ? "Işık kapalı" : level + "/13 parlaklık"), Connected);
                }
                catch (Exception error)
                {
                    retryAfterScan = true;
                    if (!IsDisposed && !pending)
                    {
                        var usbError = error as Win32Exception;
                        if (usbError != null && usbError.NativeErrorCode == 5)
                            SetStatus("USB yazma erişimi reddedildi (5).", Warning);
                        else
                            SetStatus("Ayar uygulanamadı. " + error.Message, Warning);
                    }
                }
            }
        }
        finally { sending = false; }
    }

    private void SetStatus(string message, Color color)
    {
        status.Text = message;
        status.ForeColor = color;
    }

    private static void WriteReports(string output)
    {
        using (var writer = new StreamWriter(output, false, Encoding.UTF8))
        {
            for (int mode = 0; mode < EffectNames.Length; mode++)
                writer.WriteLine(BitConverter.ToString(BladeHidModeControl.CreateLightingReport(
                    mode, CapturedBrightness(mode), CapturedSpeed(mode), 2)));
            for (int profile = 0; profile < 3; profile++)
                writer.WriteLine(BitConverter.ToString(BladeHidModeControl.CreateLightingReport(
                    1, BladeHidModeControl.MaxBrightness, 0, profile)));
        }
    }

    private static void RunCheck(string output)
    {
        var reports = new ConcurrentQueue<byte[]>();
        using (var window = new BladePlusIsik(() => true, (mode, level, pace, profile) =>
        {
            Thread.Sleep(55);
            reports.Enqueue(BladeHidModeControl.CreateLightingReport(mode, level, pace, profile));
        }))
        {
            window.ShowInTaskbar = false;
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(-12000, -12000);
            window.Show();
            Application.DoEvents();
            if (!reports.IsEmpty || window.preview.KeyCount != 105 || window.effects.Items.Count != 22)
                throw new InvalidOperationException("Başlangıç durumu hatalı.");
            window.effects.SelectedIndex = 1;
            window.ExpectReport(reports, 11, 5, 2, 0);
            window.effects.SelectedIndex = 2;
            window.ExpectReport(reports, 2, 5, 2, 0);
            window.fullBrightness.PerformClick();
            window.ExpectReport(reports, 2, 13, 2, 0);
            window.speedButtons[0].PerformClick();
            window.ExpectReport(reports, 2, 13, 0, 0);
            window.brightnessOverride = 1;
            window.SettingsChanged(false);
            window.brightnessOverride = 7;
            window.SettingsChanged(false);
            window.ExpectReport(reports, 2, 7, 0, 0);
            window.fullBrightness.PerformClick();
            window.ExpectReport(reports, 2, 13, 0, 0);
            window.effects.SelectedIndex = 0;
            window.applyDelay.Stop();
            window.ApplyPending();
            window.effects.SelectedIndex = 3;
            window.effects.SelectedIndex = 4;
            window.ExpectReport(reports, 0, 13, 0, 0);
            window.ExpectReport(reports, 4, 13, 0, 0);
            window.effects.SelectedIndex = 19;
            window.ExpectReport(reports, 1, 13, 0, 0);
            window.effects.SelectedIndex = 21;
            window.ExpectReport(reports, 1, 13, 0, 2);
            window.speed = 2;
            for (int mode = 4; mode < EffectNames.Length; mode++)
            {
                window.preview.SetEffect(mode, 13, window.speed);
                window.preview.CheckMotion();
            }
            window.effects.SelectedIndex = 1;
            window.ExpectReport(reports, 11, 13, 2, 0);
            if (!window.preview.ShowsAnimation || window.previewHint.Text != "Tahmini önizleme")
                throw new InvalidOperationException("Işık halkaları önizlemesi işaretlenmedi.");
            Thread.Sleep(230);
            using (var thumbnail = new Bitmap(window.Width, window.Height))
            {
                window.DrawToBitmap(thumbnail, new Rectangle(Point.Empty, thumbnail.Size));
                thumbnail.Save(Path.ChangeExtension(output, ".png"), ImageFormat.Png);
            }
            window.Size = window.MinimumSize;
            window.PerformLayout();
            foreach (Control control in new Control[] { window.effects, window.brightness, window.fullBrightness, window.scan })
                if (!control.Parent.ClientRectangle.Contains(control.Bounds))
                    throw new InvalidOperationException("Kontrol en küçük pencere boyutunda kesiliyor.");
            File.WriteAllText(output, "Otomatik USB gönderimi, efekt sırası, 16 yeni animasyon ve tahmini önizleme etiketi doğrulandı.");
        }
    }

    private void ExpectReport(ConcurrentQueue<byte[]> reports, int mode, int level, int pace, int profile)
    {
        var timeout = Stopwatch.StartNew();
        byte[] actual;
        while (!reports.TryDequeue(out actual))
        {
            Application.DoEvents();
            if (timeout.ElapsedMilliseconds > 3000) throw new TimeoutException("Otomatik USB komutu bekleniyor.");
            Thread.Sleep(10);
        }
        byte[] expected = BladeHidModeControl.CreateLightingReport(mode, level, pace, profile);
        if (BitConverter.ToString(actual) != BitConverter.ToString(expected))
            throw new InvalidOperationException("Beklenmeyen USB komutu: " + BitConverter.ToString(actual));
        while (sending || pending)
        {
            Application.DoEvents();
            if (timeout.ElapsedMilliseconds > 3000) throw new TimeoutException("USB yazma işlemi tamamlanmadı.");
            Thread.Sleep(10);
        }
    }

    private sealed class Effect
    {
        internal readonly string Name;
        internal readonly int Mode;
        internal readonly int Profile;

        internal Effect(string name, int mode, int profile)
        {
            Name = name;
            Mode = mode;
            Profile = profile;
        }

        public override string ToString() { return Name; }
    }

    private sealed class EffectPicker : ComboBox
    {
        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            const int paint = 0x000F;
            const int print = 0x0317;
            const int printClient = 0x0318;
            if (message.Msg == paint && IsHandleCreated)
            {
                using (var graphics = Graphics.FromHwnd(Handle)) PaintChrome(graphics);
            }
            else if ((message.Msg == print || message.Msg == printClient) && message.WParam != IntPtr.Zero)
            {
                using (var graphics = Graphics.FromHdc(message.WParam)) PaintChrome(graphics);
            }
        }

        private void PaintChrome(Graphics graphics)
        {
            int arrowWidth = SystemInformation.VerticalScrollBarWidth + 4;
            int x = Width - arrowWidth / 2;
            int y = Height / 2;
            using (var fill = new SolidBrush(BackColor))
            using (var border = new Pen(Focused ? Muted : Stroke))
            using (var arrow = new Pen(Ink, 1.2f))
            {
                graphics.FillRectangle(fill, Width - arrowWidth, 1, arrowWidth - 1, Height - 2);
                graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                graphics.DrawLines(arrow, new[] { new Point(x - 4, y - 2), new Point(x, y + 2), new Point(x + 4, y - 2) });
            }
        }
    }

    private sealed class SpeedButton : Button
    {
        protected override void OnPaint(PaintEventArgs args)
        {
            if (Enabled)
            {
                base.OnPaint(args);
                return;
            }
            using (var fill = new SolidBrush(Panel))
            using (var border = new Pen(Stroke))
            {
                args.Graphics.FillRectangle(fill, ClientRectangle);
                args.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
            TextRenderer.DrawText(args.Graphics, Text, Font, ClientRectangle, Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private sealed class BladeBrightnessSlider : Control
    {
        private readonly int maximum;
        private int level;
        internal event EventHandler UserChanged;

        internal BladeBrightnessSlider(int maximum)
        {
            this.maximum = maximum;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true;
            AccessibleName = "Fiziksel parlaklık";
            AccessibleRole = AccessibleRole.Slider;
            Cursor = Cursors.Hand;
        }

        internal int Value
        {
            get { return level; }
            set { level = Math.Max(0, Math.Min(maximum, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs args)
        {
            base.OnPaint(args);
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int width = Math.Max(1, Width - 24);
            float knob = 12 + width * Value / (float)maximum;
            using (var track = new Pen(Stroke, 4))
            using (var fill = new Pen(Accent, 4))
            using (var thumb = new SolidBrush(Accent))
            using (var tick = new Pen(Stroke))
            {
                track.StartCap = fill.StartCap = track.EndCap = fill.EndCap = LineCap.Round;
                args.Graphics.DrawLine(track, 12, 16, 12 + width, 16);
                if (Value > 0) args.Graphics.DrawLine(fill, 12, 16, knob, 16);
                args.Graphics.FillEllipse(thumb, knob - 7, 9, 14, 14);
                for (int step = 0; step <= maximum; step++)
                {
                    float x = 12 + width * step / (float)maximum;
                    args.Graphics.DrawLine(tick, x, 29, x, 33);
                }
            }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(args.Graphics, ClientRectangle);
        }

        protected override void OnMouseDown(MouseEventArgs args)
        {
            base.OnMouseDown(args);
            if (args.Button != MouseButtons.Left) return;
            Focus();
            Capture = true;
            SetFromMouse(args.X);
        }

        protected override void OnMouseMove(MouseEventArgs args)
        {
            base.OnMouseMove(args);
            if (Capture && args.Button == MouseButtons.Left) SetFromMouse(args.X);
        }

        protected override void OnMouseUp(MouseEventArgs args)
        {
            base.OnMouseUp(args);
            if (args.Button == MouseButtons.Left)
            {
                SetFromMouse(args.X);
                Capture = false;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                case Keys.Home: case Keys.End: return true;
                default: return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs args)
        {
            base.OnKeyDown(args);
            switch (args.KeyCode)
            {
                case Keys.Left: case Keys.Down: SetFromUser(Value - 1); break;
                case Keys.Right: case Keys.Up: SetFromUser(Value + 1); break;
                case Keys.Home: SetFromUser(0); break;
                case Keys.End: SetFromUser(maximum); break;
                default: return;
            }
            args.Handled = true;
        }

        protected override void OnGotFocus(EventArgs args) { base.OnGotFocus(args); Invalidate(); }
        protected override void OnLostFocus(EventArgs args) { base.OnLostFocus(args); Invalidate(); }

        private void SetFromMouse(int x)
        {
            SetFromUser((int)Math.Round((x - 12) * maximum / (double)Math.Max(1, Width - 24)));
        }

        private void SetFromUser(int value)
        {
            value = Math.Max(0, Math.Min(maximum, value));
            if (Value == value) return;
            Value = value;
            var handler = UserChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}


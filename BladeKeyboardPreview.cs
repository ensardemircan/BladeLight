using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class BladeKeyboardPreview : Control
{
    private static readonly Color[] RowColors = {
        Color.FromArgb(240, 76, 121), Color.FromArgb(246, 157, 72),
        Color.FromArgb(246, 219, 102), Color.FromArgb(69, 223, 170),
        Color.FromArgb(71, 158, 245), Color.FromArgb(159, 118, 250)
    };
    private readonly List<Keycap> keys = new List<Keycap>();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private Keycap hovered;
    private Keycap lastPressed;
    private double pressedAt;
    private double effectStartedAt;
    private const float WidthInKeys = 23f;
    private const float HeightInKeys = 6.34f;

    private int Mode { get; set; }
    internal int Brightness { get; private set; }
    private int Speed { get; set; }
    internal int KeyCount { get { return keys.Count; } }
    internal bool ShowsAnimation { get { return Mode == 2 || Mode >= 4 || (Mode == 3 && lastPressed != null); } }

    internal BladeKeyboardPreview()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = BladePlusIsik.Panel;
        Font = new Font(BladePlusIsik.InterfaceTypeface, 8.8f);
        AccessibleName = "Türkçe Q klavye önizlemesi";
        Brightness = 5;

        AddKey("Esc", 0, 0, 1);
        AddRow(0, 2, "F1 F2 F3 F4");
        AddRow(0, 6.5f, "F5 F6 F7 F8");
        AddRow(0, 11, "F9 F10 F11 F12");
        AddRow(0, 15.4f, "PrtSc ScrLk Pause");

        AddRow(1, 0, "é 1 2 3 4 5 6 7 8 9 0 * - Geri:2");
        AddRow(2, 0, "Tab:1.5 Q W E R T Y U I O P Ğ Ü");
        AddRow(3, 0, "Caps:1.75 A S D F G H J K L Ş İ ,");
        AddKey("Enter", 13.5f, 2, 1.5f, 2, true);
        AddRow(4, 0, "Shift:1.25 <> Z X C V B N M Ö Ç . Shift:2.75");
        AddRow(5, 0, "Ctrl:1.25 Win:1.25 Alt:1.25 Boşluk:6.25 AltGr:1.25 Fn:1.25 Menü:1.25 Ctrl:1.25");

        AddRow(1, 15.4f, "Ins Home PgUp");
        AddRow(2, 15.4f, "Del End PgDn");
        AddKey("↑", 16.4f, 4, 1);
        AddRow(5, 15.4f, "← ↓ →");

        AddRow(1, 18.8f, "Num / × −");
        AddRow(2, 18.8f, "7 8 9");
        AddKey("+", 21.8f, 2, 1, 2);
        AddRow(3, 18.8f, "4 5 6");
        AddRow(4, 18.8f, "1 2 3");
        AddKey("Enter", 21.8f, 4, 1, 2);
        AddRow(5, 18.8f, "0:2 .");
    }

    internal void SetEffect(int mode, int brightness, int speed)
    {
        if (Mode != mode || Speed != speed)
        {
            hovered = lastPressed = null;
            Cursor = Cursors.Default;
            effectStartedAt = clock.Elapsed.TotalSeconds;
        }
        Mode = mode;
        Brightness = brightness;
        Speed = speed;
        Invalidate();
    }

    private void AddRow(int row, float start, string entries)
    {
        float column = start;
        foreach (string entry in entries.Split(' '))
        {
            string[] fields = entry.Split(':');
            float width = fields.Length == 1 ? 1 : float.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            AddKey(fields[0], column, row, width);
            column += width;
        }
    }

    private void AddKey(string name, float column, int row, float width, float height = 1, bool isoEnter = false)
    {
        float rowOffset = row == 0 ? 0 : 0.28f;
        var shape = new RectangleF(column, row + rowOffset, width, height);
        keys.Add(new Keycap {
            Name = name, Row = row, IsoEnter = isoEnter, Shape = shape,
            X = (shape.X + shape.Width * 0.5) / WidthInKeys,
            Y = (shape.Y + shape.Height * 0.5) / HeightInKeys,
            Phase = Fraction((keys.Count + 1) * 0.61803398875)
        });
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Keycap hit = Mode == 3 ? Hit(e.Location) : null;
        if (hit == hovered) return;
        hovered = hit;
        Cursor = hit == null ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = null;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Mode != 3 || e.Button != MouseButtons.Left) return;
        Keycap hit = Hit(e.Location);
        if (hit == null) return;
        lastPressed = hit;
        pressedAt = clock.Elapsed.TotalSeconds;
        Invalidate();
    }

    private Keycap Hit(Point point)
    {
        float cellWidth, cellHeight, originX, originY;
        LayoutKeys(out cellWidth, out cellHeight, out originX, out originY);
        foreach (var key in keys)
        {
            RectangleF box = KeyBounds(key, cellWidth, cellHeight, originX, originY);
            if (!box.Contains(point)) continue;
            if (key.IsoEnter && point.Y > box.Top + cellHeight && point.X < box.Left + cellWidth * 0.24f)
                continue;
            return key;
        }
        return null;
    }

    private void LayoutKeys(out float cellWidth, out float cellHeight, out float originX, out float originY)
    {
        cellWidth = Math.Max(1, (Width - 44f) / WidthInKeys);
        cellHeight = Math.Min(cellWidth * 0.96f, Math.Max(1, (Height - 32f) / HeightInKeys));
        originX = (Width - WidthInKeys * cellWidth) * 0.5f;
        originY = (Height - HeightInKeys * cellHeight) * 0.5f;
    }

    private static RectangleF KeyBounds(Keycap key, float cellWidth, float cellHeight, float x, float y)
    {
        return new RectangleF(x + key.Shape.X * cellWidth, y + key.Shape.Y * cellHeight,
            Math.Max(1, key.Shape.Width * cellWidth - 4), Math.Max(1, key.Shape.Height * cellHeight - 4));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        float width, height, x, y;
        LayoutKeys(out width, out height, out x, out y);
        if (width < 6 || height < 6) return;

        var caseBounds = new RectangleF(2, y - 13, Width - 5, 6.34f * height + 27);
        using (var casePath = Rounded(caseBounds, 10))
        using (var caseFill = new LinearGradientBrush(caseBounds, Color.FromArgb(36, 37, 39),
            Color.FromArgb(20, 21, 23), LinearGradientMode.Vertical))
        using (var caseEdge = new Pen(Color.FromArgb(68, 70, 72)))
        {
            graphics.FillPath(caseFill, casePath);
            graphics.DrawPath(caseEdge, casePath);
        }
        DrawControls(graphics, x, y, width, height);

        double now = clock.Elapsed.TotalSeconds;
        if (Mode == 3 && now - pressedAt >= 1.2) lastPressed = null;
        double phase = (now - effectStartedAt) * (0.42 + Speed * 0.38);
        double strength = Brightness / (double)BladeHidModeControl.MaxBrightness;
        foreach (var key in keys)
        {
            RectangleF box = KeyBounds(key, width, height, x, y);
            double level = EffectLevel(key, phase, now - pressedAt) * strength;
            Color glow = RowColors[key.Row];
            using (var face = KeyShape(key, box, width, height))
            using (var fill = new LinearGradientBrush(box, Mix(Color.FromArgb(43, 45, 48), glow, level * 0.37),
                Mix(Color.FromArgb(31, 32, 35), glow, level * 0.14), LinearGradientMode.Vertical))
            using (var edge = new Pen(Mix(Color.FromArgb(68, 71, 74), glow, level * 0.60),
                hovered == key ? 2 : 1))
            {
                graphics.FillPath(fill, face);
                graphics.DrawPath(edge, face);
            }
            TextRenderer.DrawText(graphics, key.Name, Font, Rectangle.Round(box), Color.FromArgb(243, 242, 239),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private void DrawControls(Graphics graphics, float x, float y, float width, float height)
    {
        var knob = new RectangleF(x + 21.82f * width, y + 1, height - 6, height - 6);
        using (var knobFill = new SolidBrush(Color.FromArgb(34, 35, 37)))
        using (var ring = new Pen(Color.FromArgb(90, 93, 96), 1.2f))
        {
            graphics.FillEllipse(knobFill, knob);
            graphics.DrawEllipse(ring, knob);
            for (int profile = 0; profile < 3; profile++)
            {
                var button = new RectangleF(x + (19.12f + profile * 0.86f) * width, y + height * 0.14f,
                    height * 0.63f, height * 0.63f);
                graphics.FillEllipse(knobFill, button);
                graphics.DrawEllipse(ring, button);
                TextRenderer.DrawText(graphics, "M" + (profile + 1), Font, Rectangle.Round(button),
                    Color.FromArgb(195, 196, 195),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
        TextRenderer.DrawText(graphics, "☼", Font, Rectangle.Round(knob), Color.FromArgb(209, 199, 183),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static GraphicsPath KeyShape(Keycap key, RectangleF box, float width, float height)
    {
        if (!key.IsoEnter) return Rounded(box, 3);
        var shape = new GraphicsPath();
        float inset = width * 0.24f;
        shape.AddPolygon(new[] { new PointF(box.Left, box.Top), new PointF(box.Right, box.Top),
            new PointF(box.Right, box.Bottom), new PointF(box.Left + inset, box.Bottom),
            new PointF(box.Left + inset, box.Top + height), new PointF(box.Left, box.Top + height) });
        return shape;
    }

    private static GraphicsPath Rounded(RectangleF box, float radius)
    {
        float diameter = Math.Min(radius * 2, Math.Min(box.Width, box.Height));
        var path = new GraphicsPath();
        path.AddArc(box.Left, box.Top, diameter, diameter, 180, 90);
        path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 90);
        path.AddArc(box.Right - diameter, box.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(box.Left, box.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Color Mix(Color baseColor, Color glow, double value)
    {
        double blend = Math.Max(0, Math.Min(1, value));
        return Color.FromArgb((int)(baseColor.R + (glow.R - baseColor.R) * blend),
            (int)(baseColor.G + (glow.G - baseColor.G) * blend),
            (int)(baseColor.B + (glow.B - baseColor.B) * blend));
    }

    private double EffectLevel(Keycap key, double phase, double age)
    {
        double x = key.X;
        double y = key.Y;
        switch (Mode)
        {
            case 0: return 1;
            case 2: return 0.12 + 0.88 * Wave(phase * 0.65);
            case 3: return lastPressed == key ? Ease(age * (1 + Speed * 0.3)) : 1;
            // These desktop previews interpret effect names. The keyboard runs its own animations.
            case 4: return 0.14 + 0.86 * Band(x + y * 0.15 - phase * 0.55, 0.24);
            case 5: return 0.06 + 0.94 * Trail(x, phase * 0.72 + y * 0.13, 0.37);
            case 6: return 0.20 + 0.80 * Wave(x * 1.35 - phase * 0.64);
            case 7: return Band(Distance(x, y, 0.70, 0.20) * 1.3 - phase * 0.78, 0.13);
            case 8:
                return 0.07 + 0.93 * Glow(Distance(x, y, Wave(phase * 0.36), Wave(phase * 0.54)), 0.22);
            case 9: return 0.10 + 0.90 * Band(x + y * 0.45 - phase * 0.95, 0.12);
            case 10: return 1 - 0.92 * Band(x - y * 0.10 + phase * 0.5, 0.28);
            case 11: return 0.10 + 0.90 * Band(Distance(x, y, 0.50, 0.50) * 2.6 - phase * 0.86, 0.22);
            case 12: return 0.20 + 0.80 * Wave(y * 1.25 - phase * 0.55);
            case 13: return 0.12 + 0.88 * Band(x * 3.0 - phase * 0.9, 0.26);
            case 14:
                double angle = Math.Atan2((y - 0.50) * 0.52, x - 0.50) / (Math.PI * 2);
                return 0.10 + 0.90 * Band(angle - phase * 0.47, 0.29);
            case 15:
                double rowPath = (key.Row % 2 == 0 ? x : 1 - x) + key.Row;
                return 0.06 + 0.94 * Trail(rowPath / RowColors.Length, phase * 0.34, 0.24);
            case 16:
                double twinkle = Wave(phase * (0.8 + key.Phase * 0.45) + key.Phase);
                return 0.08 + 0.92 * Ease((twinkle - 0.70) / 0.30);
            case 17:
                double snake = 0.50 + 0.34 * Math.Sin((x * 1.7 - phase * 0.60) * Math.PI * 2);
                return Glow(y - snake, 0.30) * Trail(x, phase * 0.57, 0.53);
            case 18: return 0.08 + 0.92 * Band(x * 0.9 + y * 0.8 - phase * 0.75, 0.30);
            case 19:
                double wave = 0.50 + 0.32 * Math.Sin((x * 1.5 - phase * 0.63) * Math.PI * 2);
                return 0.08 + 0.92 * Glow(y - wave, 0.39);
            default: return 0;
        }
    }

    private static double Wave(double phase) { return 0.5 + Math.Sin(phase * 2 * Math.PI) / 2.0; }
    private static double Fraction(double phase) { return phase - Math.Floor(phase); }

    private static double Ease(double value)
    {
        value = Math.Max(0, Math.Min(1, value));
        return value * value * (3 - 2 * value);
    }

    private static double Distance(double x, double y, double centerX, double centerY)
    {
        double dx = x - centerX;
        double dy = (y - centerY) * 0.52;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double Glow(double distance, double width) { return Ease(1 - Math.Abs(distance) / width); }

    private static double Band(double phase, double width)
    {
        return Glow(Fraction(phase + 0.5) - 0.5, width);
    }

    private static double Trail(double position, double head, double length)
    {
        double distance = Fraction(head - position + 0.06);
        return Ease(distance / 0.06) * Ease((length - distance) / (length - 0.06));
    }

    internal void CheckMotion()
    {
        foreach (var key in keys)
        {
            double first = EffectLevel(key, 0.17, 0);
            double next = EffectLevel(key, 0.63, 0);
            if (first < 0 || first > 1 || next < 0 || next > 1)
                throw new InvalidOperationException("Preview level out of range for mode " + Mode);
        }
        if (!keys.Exists(key => Math.Abs(EffectLevel(key, 0.17, 0) - EffectLevel(key, 0.63, 0)) > 0.05))
            throw new InvalidOperationException("Preview motion missing for mode " + Mode);
    }

    private sealed class Keycap
    {
        internal string Name;
        internal int Row;
        internal RectangleF Shape;
        internal bool IsoEnter;
        internal double X;
        internal double Y;
        internal double Phase;
    }
}

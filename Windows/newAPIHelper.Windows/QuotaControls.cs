using System.Drawing.Drawing2D;

namespace NewAPIHelper.Windows;

internal static class UiPalette
{
    public static readonly Color Canvas = Color.FromArgb(244, 246, 248);
    public static readonly Color Surface = Color.FromArgb(255, 255, 255);
    public static readonly Color SurfaceMuted = Color.FromArgb(248, 250, 251);
    public static readonly Color Border = Color.FromArgb(218, 224, 229);
    public static readonly Color Text = Color.FromArgb(28, 32, 36);
    public static readonly Color TextMuted = Color.FromArgb(102, 110, 118);
    public static readonly Color TextFaint = Color.FromArgb(139, 146, 153);
    public static readonly Color Accent = Color.FromArgb(24, 181, 184);
    public static readonly Color AccentDark = Color.FromArgb(10, 132, 136);
    public static readonly Color Success = Color.FromArgb(35, 183, 85);
    public static readonly Color Warning = Color.FromArgb(219, 145, 31);
    public static readonly Color Critical = Color.FromArgb(210, 66, 66);
    public static readonly Color Blue = Color.FromArgb(35, 122, 224);

    public static Color ForRemaining(int? remainingPercent)
    {
        if (!remainingPercent.HasValue) return TextFaint;
        if (remainingPercent.Value < 10) return Critical;
        if (remainingPercent.Value < 50) return Warning;
        return Accent;
    }
}

internal sealed class RoundedPanel : Panel
{
    public int CornerRadius { get; set; } = 16;
    public Color BorderColor { get; set; } = UiPalette.Border;

    public RoundedPanel()
    {
        DoubleBuffered = true;
        BackColor = UiPalette.Surface;
        Padding = new Padding(1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = DrawingHelpers.RoundRect(rect, CornerRadius);
        using var pen = new Pen(BorderColor);
        e.Graphics.DrawPath(pen, path);
    }
}

internal sealed class RoundedButton : Button
{
    private bool _hovered;
    private bool _pressed;

    public Color NormalBackColor { get; set; } = UiPalette.Surface;
    public Color HoverBackColor { get; set; } = UiPalette.SurfaceMuted;
    public Color PressedBackColor { get; set; } = Color.FromArgb(235, 239, 242);
    public Color BorderColor { get; set; } = UiPalette.Border;
    public int CornerRadius { get; set; } = 8;

    public RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = DrawingHelpers.RoundRect(rect, CornerRadius);
        var back = !Enabled ? Color.FromArgb(235, 238, 240) : _pressed ? PressedBackColor : _hovered ? HoverBackColor : NormalBackColor;
        using var brush = new SolidBrush(back);
        pevent.Graphics.FillPath(brush, path);
        if (BorderColor.A > 0)
        {
            using var pen = new Pen(BorderColor);
            pevent.Graphics.DrawPath(pen, path);
        }

        var textColor = Enabled ? ForeColor : UiPalette.TextFaint;
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            ClientRectangle,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            var focusRect = Rectangle.Inflate(ClientRectangle, -4, -4);
            ControlPaint.DrawFocusRectangle(pevent.Graphics, focusRect, textColor, back);
        }
    }
}

internal enum WindowIcon
{
    Refresh,
    Open,
    Close
}

internal sealed class IconButton : Control
{
    private bool _hovered;
    private bool _pressed;

    public WindowIcon Icon { get; set; }
    public Color IconColor { get; set; } = Color.FromArgb(66, 72, 77);

    public IconButton()
    {
        Size = new Size(28, 28);
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = true;
        Focus();
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_hovered || _pressed)
        {
            var fill = _pressed ? Color.FromArgb(222, 226, 229) : Color.FromArgb(234, 237, 239);
            using var brush = new SolidBrush(fill);
            e.Graphics.FillEllipse(brush, 1, 1, Width - 3, Height - 3);
        }

        using var pen = new Pen(IconColor, 1.7F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        var cx = Width / 2F;
        var cy = Height / 2F;
        switch (Icon)
        {
            case WindowIcon.Refresh:
                e.Graphics.DrawArc(pen, cx - 7, cy - 7, 14, 14, -55, 285);
                e.Graphics.DrawLines(pen, new[]
                {
                    new PointF(cx + 3.5F, cy - 8F),
                    new PointF(cx + 7F, cy - 7F),
                    new PointF(cx + 6.5F, cy - 3.5F)
                });
                break;
            case WindowIcon.Open:
                e.Graphics.DrawRectangle(pen, cx - 7, cy - 6, 11, 10);
                e.Graphics.DrawRectangle(pen, cx - 3, cy - 3, 11, 10);
                break;
            case WindowIcon.Close:
                e.Graphics.DrawLine(pen, cx - 6, cy - 6, cx + 6, cy + 6);
                e.Graphics.DrawLine(pen, cx + 6, cy - 6, cx - 6, cy + 6);
                break;
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -2, -2));
        }
    }
}

internal sealed class RingGauge : Control
{
    private int? _remainingPercent;

    public int? RemainingPercent
    {
        get => _remainingPercent;
        set
        {
            _remainingPercent = value.HasValue ? Math.Clamp(value.Value, 0, 100) : null;
            Invalidate();
        }
    }

    public float StrokeWidth { get; set; } = 10F;
    public Color TrackColor { get; set; } = Color.FromArgb(228, 232, 234);

    public RingGauge()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var inset = StrokeWidth / 2F + 2F;
        var diameter = Math.Min(Width, Height) - inset * 2F;
        var rect = new RectangleF((Width - diameter) / 2F, (Height - diameter) / 2F, diameter, diameter);
        using var trackPen = new Pen(TrackColor, StrokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        e.Graphics.DrawArc(trackPen, rect, -90, 359.9F);

        if (_remainingPercent.HasValue && _remainingPercent.Value > 0)
        {
            using var valuePen = new Pen(UiPalette.ForRemaining(_remainingPercent), StrokeWidth)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            e.Graphics.DrawArc(valuePen, rect, -90, 360F * _remainingPercent.Value / 100F);
        }

        var text = _remainingPercent.HasValue ? $"{_remainingPercent.Value}%" : "--";
        var fontSize = Math.Max(15F, Math.Min(Width, Height) * 0.22F);
        using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        TextRenderer.DrawText(
            e.Graphics,
            text,
            font,
            ClientRectangle,
            UiPalette.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

internal sealed class LinearQuotaBar : Control
{
    private int _value;

    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, 0, 100);
            Invalidate();
        }
    }

    public LinearQuotaBar()
    {
        Height = 8;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var track = DrawingHelpers.RoundRect(rect, Height / 2);
        using var trackBrush = new SolidBrush(Color.FromArgb(228, 232, 234));
        e.Graphics.FillPath(trackBrush, track);
        var fillWidth = (int)Math.Round(Width * Value / 100D);
        if (fillWidth <= 0) return;
        var fillRect = new Rectangle(0, 0, Math.Max(Height, fillWidth), Height - 1);
        using var fill = DrawingHelpers.RoundRect(fillRect, Height / 2);
        using var fillBrush = new SolidBrush(UiPalette.ForRemaining(100 - Value));
        e.Graphics.FillPath(fillBrush, fill);
    }
}

internal sealed class StatusDot : Control
{
    public Color DotColor { get; set; } = UiPalette.TextFaint;

    public StatusDot()
    {
        Size = new Size(12, 12);
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(DotColor);
        e.Graphics.FillEllipse(brush, 2, 2, Width - 4, Height - 4);
    }
}

internal static class DrawingHelpers
{
    public static GraphicsPath RoundRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Max(2, Math.Min(radius * 2, Math.Min(rect.Width, rect.Height)));
        var arc = new Rectangle(rect.Location, new Size(diameter, diameter));
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

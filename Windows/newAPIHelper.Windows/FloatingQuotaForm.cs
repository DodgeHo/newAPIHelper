using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using NewAPIHelper.Windows.Models;

namespace NewAPIHelper.Windows;

internal sealed class FloatingQuotaForm : Form
{
    private const int SurfaceWidth = 430;
    private const int SurfaceHeight = 144;
    private const int CardInset = 7;
    private const int CardRadius = 18;
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;
    private const int WmExitSizeMove = 0x0232;
    private const int WsExLayered = 0x00080000;
    private const int WsExToolWindow = 0x00000080;
    private const byte AcSrcOver = 0x00;
    private const byte AcSrcAlpha = 0x01;
    private const int UlwAlpha = 0x00000002;

    private static readonly Color Warning = Color.FromArgb(245, 181, 68);
    private static readonly Color Critical = Color.FromArgb(255, 107, 107);
    private static readonly Color Info = Color.FromArgb(104, 167, 255);

    private readonly ToolTip _toolTip = new()
    {
        InitialDelay = 450,
        ReshowDelay = 100,
        AutoPopDelay = 4000,
        ShowAlways = true
    };

    private string _title = "newAPI";
    private string _remaining = "--";
    private string _usage = "已用 -- / 总额 --";
    private string _status = "等待同步";
    private Color _backgroundColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultBackgroundColor,
        FloatingThemes.DefaultBackgroundColor);
    private Color _primaryTextColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultPrimaryTextColor,
        FloatingThemes.DefaultPrimaryTextColor);
    private Color _accentColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultAccentColor,
        FloatingThemes.DefaultAccentColor);
    private Color _secondaryTextColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultSecondaryTextColor,
        FloatingThemes.DefaultSecondaryTextColor);
    private Color _amountColor;
    private Color _statusColor;
    private int? _remainingPercent;
    private int _backgroundOpacity = 88;
    private int _textOpacity = 100;
    private bool _showGauge = true;
    private bool _showUsage;
    private bool _refreshEnabled = true;
    private FloatingAction _hoveredAction;
    private FloatingAction _pressedAction;

    public event EventHandler? RefreshRequested;
    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? HideRequested;
    public event EventHandler<Point>? PositionCommitted;

    public FloatingQuotaForm(AppConfig config)
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        Size = new Size(SurfaceWidth, SurfaceHeight);
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开主面板", null, (_, _) => OpenDashboardRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("立即刷新", null, (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("隐藏悬浮窗", null, (_, _) => HideRequested?.Invoke(this, EventArgs.Empty));
        ContextMenuStrip = menu;

        ApplyOptions(config);
        RestorePosition(config);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= WsExLayered | WsExToolWindow;
            return parameters;
        }
    }

    public void ShowSurface()
    {
        if (!Visible)
        {
            base.Show();
        }

        TopMost = true;
        RenderSurface();
        BringToFront();
    }

    public void HideSurface()
    {
        base.Hide();
    }

    public void ApplyOptions(AppConfig config)
    {
        _title = string.IsNullOrWhiteSpace(config.DisplayName) ? "newAPI" : config.DisplayName.Trim();
        _showGauge = config.FloatingShowPercentageGauge;
        _showUsage = config.FloatingShowUsageLine;
        _backgroundOpacity = Math.Clamp(config.FloatingBackgroundOpacityPercent, 35, 100);
        _textOpacity = Math.Clamp(config.FloatingTextOpacityPercent, 50, 100);
        _backgroundColor = FloatingThemes.ParseColor(config.FloatingBackgroundColor, FloatingThemes.DefaultBackgroundColor);
        _primaryTextColor = FloatingThemes.ParseColor(config.FloatingPrimaryTextColor, FloatingThemes.DefaultPrimaryTextColor);
        _accentColor = FloatingThemes.ParseColor(config.FloatingAccentColor, FloatingThemes.DefaultAccentColor);
        _secondaryTextColor = FloatingThemes.ParseColor(config.FloatingSecondaryTextColor, FloatingThemes.DefaultSecondaryTextColor);
        if (_remainingPercent.HasValue)
        {
            _amountColor = AmountColor(_remainingPercent.Value);
        }
        else if (_amountColor != Critical)
        {
            _amountColor = _primaryTextColor;
        }
        if (_statusColor != Info && _statusColor != Critical) _statusColor = _secondaryTextColor;
        TopMost = true;
        RenderSurface();
    }

    public void SetLoading()
    {
        _status = "正在同步额度";
        _statusColor = Info;
        _refreshEnabled = false;
        RenderSurface();
    }

    public void SetSnapshot(QuotaSnapshot snapshot)
    {
        _remainingPercent = Math.Clamp(100 - snapshot.UsedPercent, 0, 100);
        _remaining = FormatAmount(snapshot.Remaining, snapshot.Unit);
        _usage = $"已用 {FormatAmount(snapshot.Used, snapshot.Unit)} / 总额 {FormatAmount(snapshot.Total, snapshot.Unit)}";
        _status = $"{snapshot.FetchedAt.LocalDateTime:HH:mm} 更新";
        _amountColor = AmountColor(_remainingPercent.Value);
        _statusColor = _secondaryTextColor;
        _refreshEnabled = true;
        RenderSurface();
    }

    public void SetError(string message)
    {
        _remainingPercent = null;
        _remaining = "暂不可用";
        _usage = TrimMessage(message, 34);
        _status = _showUsage ? "点击刷新重试" : $"查询失败：{TrimMessage(message, 28)}";
        _amountColor = Critical;
        _statusColor = Critical;
        _refreshEnabled = true;
        RenderSurface();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RenderSurface();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RenderSurface();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        RenderSurface();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var action = HitTestAction(e.Location);
        if (action == _hoveredAction) return;

        _hoveredAction = action;
        Cursor = action == FloatingAction.None ? Cursors.SizeAll : Cursors.Hand;
        _toolTip.SetToolTip(this, TooltipFor(action));
        RenderSurface();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredAction == FloatingAction.None && _pressedAction == FloatingAction.None) return;

        _hoveredAction = FloatingAction.None;
        _pressedAction = FloatingAction.None;
        Cursor = Cursors.Default;
        RenderSurface();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        var action = HitTestAction(e.Location);
        if (action == FloatingAction.None)
        {
            BeginDrag();
            return;
        }

        if (action == FloatingAction.Refresh && !_refreshEnabled) return;
        _pressedAction = action;
        Capture = true;
        RenderSurface();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _pressedAction == FloatingAction.None) return;

        var pressed = _pressedAction;
        var shouldInvoke = HitTestAction(e.Location) == pressed;
        _pressedAction = FloatingAction.None;
        Capture = false;
        RenderSurface();

        if (!shouldInvoke) return;
        switch (pressed)
        {
            case FloatingAction.Refresh:
                RefreshRequested?.Invoke(this, EventArgs.Empty);
                break;
            case FloatingAction.Open:
                OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
                break;
            case FloatingAction.Close:
                HideRequested?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        if (_hoveredAction == FloatingAction.None)
        {
            OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmExitSizeMove)
        {
            PositionCommitted?.Invoke(this, Location);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
            ContextMenuStrip?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RenderSurface()
    {
        if (!IsHandleCreated || IsDisposed || Width <= 0 || Height <= 0) return;

        using var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            DrawBackdrop(graphics);
            DrawHeader(graphics);
            DrawQuota(graphics);
            DrawFooter(graphics);
        }

        SetLayeredBitmap(bitmap);
    }

    private void DrawBackdrop(Graphics graphics)
    {
        for (var spread = 0; spread < CardInset; spread++)
        {
            var shadowRect = new Rectangle(
                spread,
                spread + 1,
                Width - spread * 2 - 1,
                Height - spread * 2 - 2);
            var alpha = Math.Max(2, (_backgroundOpacity * (spread + 1)) / 44);
            using var shadowPath = DrawingHelpers.RoundRect(shadowRect, CardRadius + CardInset - spread);
            using var shadowBrush = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0));
            graphics.FillPath(shadowBrush, shadowPath);
        }

        var cardRect = new Rectangle(CardInset, CardInset, Width - CardInset * 2 - 1, Height - CardInset * 2 - 1);
        using var cardPath = DrawingHelpers.RoundRect(cardRect, CardRadius);
        using var cardBrush = new SolidBrush(Color.FromArgb((int)Math.Round(_backgroundOpacity * 2.55), _backgroundColor));
        graphics.FillPath(cardBrush, cardPath);

        var borderAlpha = Math.Clamp((int)Math.Round(_backgroundOpacity * 0.42), 16, 48);
        using var borderPen = new Pen(Color.FromArgb(
            borderAlpha,
            _primaryTextColor.R,
            _primaryTextColor.G,
            _primaryTextColor.B));
        graphics.DrawPath(borderPen, cardPath);
    }

    private void DrawHeader(Graphics graphics)
    {
        var refreshRect = ActionRectangle(FloatingAction.Refresh);
        var titleRect = new RectangleF(24, 13, refreshRect.Left - 38, 30);
        using var titleFont = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold, GraphicsUnit.Pixel);
        DrawText(graphics, _title, titleFont, Ink(_primaryTextColor), titleRect, StringAlignment.Near);

        DrawAction(graphics, FloatingAction.Refresh);
        DrawAction(graphics, FloatingAction.Open);
        DrawAction(graphics, FloatingAction.Close);
    }

    private void DrawQuota(Graphics graphics)
    {
        var gaugeWidth = _showGauge ? 72 : 0;
        var contentRight = Width - 24 - gaugeWidth;

        using var captionFont = new Font("Microsoft YaHei UI", 12F, FontStyle.Regular, GraphicsUnit.Pixel);
        DrawText(
            graphics,
            "剩余额度",
            captionFont,
            Ink(_accentColor, 0.92F),
            new RectangleF(24, 43, contentRight - 24, 18),
            StringAlignment.Near);

        var amountRect = new RectangleF(22, 57, contentRight - 22, 48);
        var amountSize = FitFontSize(graphics, _remaining, "Segoe UI Variable Display", FontStyle.Bold, 38F, 27F, amountRect.Width);
        using var amountFont = new Font("Segoe UI Variable Display", amountSize, FontStyle.Bold, GraphicsUnit.Pixel);
        DrawText(graphics, _remaining, amountFont, Ink(_amountColor), amountRect, StringAlignment.Near);

        if (_showGauge)
        {
            DrawGauge(graphics, new RectangleF(Width - 79, 50, 54, 54));
        }
    }

    private void DrawFooter(Graphics graphics)
    {
        using var footerFont = new Font("Microsoft YaHei UI", 12F, FontStyle.Regular, GraphicsUnit.Pixel);
        const float footerY = 111;

        if (_showUsage)
        {
            DrawText(
                graphics,
                _usage,
                footerFont,
                Ink(_secondaryTextColor, 0.9F),
                new RectangleF(24, footerY, 255, 20),
                StringAlignment.Near);
            DrawText(
                graphics,
                _status,
                footerFont,
                Ink(_statusColor),
                new RectangleF(281, footerY, Width - 306, 20),
                StringAlignment.Far);
            return;
        }

        using var dotBrush = new SolidBrush(Ink(_statusColor == Critical ? Critical : _accentColor, 0.9F));
        graphics.FillEllipse(dotBrush, 24, 118, 6, 6);
        DrawText(
            graphics,
            _status,
            footerFont,
            Ink(_statusColor),
            new RectangleF(36, footerY, Width - 60, 20),
            StringAlignment.Near);
    }

    private void DrawGauge(Graphics graphics, RectangleF bounds)
    {
        const float strokeWidth = 5F;
        var inset = strokeWidth / 2F + 1F;
        var arcRect = RectangleF.Inflate(bounds, -inset, -inset);

        using var trackPen = new Pen(Ink(_secondaryTextColor, 0.45F), strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawArc(trackPen, arcRect, -90, 359.9F);

        if (_remainingPercent.HasValue && _remainingPercent.Value > 0)
        {
            using var valuePen = new Pen(Ink(GaugeColor(_remainingPercent.Value)), strokeWidth)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            graphics.DrawArc(valuePen, arcRect, -90, 360F * _remainingPercent.Value / 100F);
        }

        var text = _remainingPercent.HasValue ? $"{_remainingPercent.Value}%" : "--";
        var fontSize = text.Length >= 4 ? 12F : 13F;
        using var gaugeFont = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        DrawText(graphics, text, gaugeFont, Ink(_primaryTextColor), bounds, StringAlignment.Center);
    }

    private void DrawAction(Graphics graphics, FloatingAction action)
    {
        var bounds = ActionRectangle(action);
        var active = _pressedAction == action;
        var hovered = _hoveredAction == action;
        var enabled = action != FloatingAction.Refresh || _refreshEnabled;

        if (hovered || active)
        {
            var fillAlpha = active ? 34 : 22;
            using var path = DrawingHelpers.RoundRect(bounds, 8);
            using var fill = new SolidBrush(Color.FromArgb(
                fillAlpha,
                _primaryTextColor.R,
                _primaryTextColor.G,
                _primaryTextColor.B));
            graphics.FillPath(fill, path);
        }

        var iconColor = enabled ? Ink(_primaryTextColor, hovered ? 1F : 0.72F) : Ink(_secondaryTextColor, 0.45F);
        using var pen = new Pen(iconColor, 1.7F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        var cx = bounds.Left + bounds.Width / 2F;
        var cy = bounds.Top + bounds.Height / 2F;
        switch (action)
        {
            case FloatingAction.Refresh:
                graphics.DrawArc(pen, cx - 7, cy - 7, 14, 14, -55, 285);
                graphics.DrawLines(pen, new[]
                {
                    new PointF(cx + 6.7F, cy - 6.7F),
                    new PointF(cx + 6.6F, cy - 1.8F),
                    new PointF(cx + 2.2F, cy - 4.2F)
                });
                break;
            case FloatingAction.Open:
                graphics.DrawRectangle(pen, cx - 7, cy - 6, 10, 9);
                graphics.DrawRectangle(pen, cx - 3, cy - 2, 10, 9);
                break;
            case FloatingAction.Close:
                graphics.DrawLine(pen, cx - 5.5F, cy - 5.5F, cx + 5.5F, cy + 5.5F);
                graphics.DrawLine(pen, cx + 5.5F, cy - 5.5F, cx - 5.5F, cy + 5.5F);
                break;
        }
    }

    private void SetLayeredBitmap(Bitmap bitmap)
    {
        var screenDc = NativeMethods.GetDC(IntPtr.Zero);
        var memoryDc = NativeMethods.CreateCompatibleDC(screenDc);
        var bitmapHandle = IntPtr.Zero;
        var previousBitmap = IntPtr.Zero;

        try
        {
            bitmapHandle = bitmap.GetHbitmap(Color.FromArgb(0));
            previousBitmap = NativeMethods.SelectObject(memoryDc, bitmapHandle);
            var destination = Location;
            var size = bitmap.Size;
            var source = Point.Empty;
            var blend = new BlendFunction
            {
                BlendOp = AcSrcOver,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = AcSrcAlpha
            };

            NativeMethods.UpdateLayeredWindow(
                Handle,
                screenDc,
                ref destination,
                ref size,
                memoryDc,
                ref source,
                0,
                ref blend,
                UlwAlpha);
        }
        finally
        {
            if (previousBitmap != IntPtr.Zero) NativeMethods.SelectObject(memoryDc, previousBitmap);
            if (bitmapHandle != IntPtr.Zero) NativeMethods.DeleteObject(bitmapHandle);
            NativeMethods.DeleteDC(memoryDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    private FloatingAction HitTestAction(Point point)
    {
        foreach (var action in new[] { FloatingAction.Refresh, FloatingAction.Open, FloatingAction.Close })
        {
            if (ActionRectangle(action).Contains(point)) return action;
        }

        return FloatingAction.None;
    }

    private Rectangle ActionRectangle(FloatingAction action)
    {
        var offset = action switch
        {
            FloatingAction.Refresh => 104,
            FloatingAction.Open => 72,
            FloatingAction.Close => 40,
            _ => 0
        };
        return new Rectangle(Width - offset, 13, 28, 28);
    }

    private static string TooltipFor(FloatingAction action)
    {
        return action switch
        {
            FloatingAction.Refresh => "刷新额度",
            FloatingAction.Open => "打开主面板",
            FloatingAction.Close => "隐藏悬浮窗",
            _ => "拖动悬浮窗"
        };
    }

    private static void DrawText(
        Graphics graphics,
        string text,
        Font font,
        Color color,
        RectangleF bounds,
        StringAlignment alignment)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = alignment,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        graphics.DrawString(text, font, brush, bounds, format);
    }

    private Color Ink(Color color, float strength = 1F)
    {
        var alpha = (int)Math.Round(color.A * (_textOpacity / 100F) * Math.Clamp(strength, 0F, 1F));
        return Color.FromArgb(Math.Clamp(alpha, 0, 255), color.R, color.G, color.B);
    }

    private static float FitFontSize(
        Graphics graphics,
        string text,
        string family,
        FontStyle style,
        float maximum,
        float minimum,
        float availableWidth)
    {
        for (var size = maximum; size >= minimum; size -= 1F)
        {
            using var font = new Font(family, size, style, GraphicsUnit.Pixel);
            if (graphics.MeasureString(text, font, int.MaxValue, StringFormat.GenericTypographic).Width <= availableWidth)
            {
                return size;
            }
        }

        return minimum;
    }

    private void BeginDrag()
    {
        NativeMethods.ReleaseCapture();
        NativeMethods.SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
    }

    private void RestorePosition(AppConfig config)
    {
        if (config.FloatingWindowX.HasValue && config.FloatingWindowY.HasValue)
        {
            var requested = new Rectangle(config.FloatingWindowX.Value, config.FloatingWindowY.Value, Width, Height);
            if (Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(requested)))
            {
                Location = requested.Location;
                return;
            }
        }

        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = new Point(area.Right - Width - 24, area.Bottom - Height - 24);
    }

    private Color AmountColor(int remainingPercent)
    {
        if (remainingPercent < 10) return Critical;
        if (remainingPercent < 35) return Warning;
        return _primaryTextColor;
    }

    private Color GaugeColor(int remainingPercent)
    {
        if (remainingPercent < 10) return Critical;
        if (remainingPercent < 35) return Warning;
        return _accentColor;
    }

    private static string FormatAmount(decimal value, string unit)
    {
        return unit == "$" ? $"{unit}{value:N2}" : $"{value:N2} {unit}";
    }

    private static string TrimMessage(string value, int maxLength)
    {
        var singleLine = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return singleLine.Length <= maxLength ? singleLine : singleLine[..(maxLength - 1)] + "...";
    }

    private enum FloatingAction
    {
        None,
        Refresh,
        Open,
        Close
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BlendFunction
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr windowHandle);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int ReleaseDC(IntPtr windowHandle, IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteDC(IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr graphicsObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteObject(IntPtr graphicsObject);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr windowHandle,
            IntPtr destinationDeviceContext,
            ref Point destination,
            ref Size size,
            IntPtr sourceDeviceContext,
            ref Point source,
            int colorKey,
            ref BlendFunction blend,
            int flags);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr windowHandle, int message, IntPtr wParam, IntPtr lParam);
    }
}

using System.Diagnostics;
using NewAPIHelper.Windows.Models;
using NewAPIHelper.Windows.Services;

namespace NewAPIHelper.Windows;

internal sealed class MainForm : Form
{
    private readonly ConfigStore _configStore = new();
    private readonly QuotaClient _quotaClient = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new();
    private readonly Icon _applicationIcon;
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _floatingTrayItem;
    private readonly FloatingQuotaForm _floatingForm;

    private readonly Panel _contentHost = new();
    private readonly Panel _overviewPage = new();
    private readonly Panel _settingsPage = new();
    private readonly Panel _settingsScroll = new();
    private readonly RoundedButton _overviewNavButton = new();
    private readonly RoundedButton _settingsNavButton = new();
    private readonly StatusDot _headerStatusDot = new();
    private readonly Label _headerStatusLabel = new();

    private readonly Label _statusLabel = new();
    private readonly Label _planLabel = new();
    private readonly Label _remainingLabel = new();
    private readonly Label _usageLabel = new();
    private readonly Label _updatedLabel = new();
    private readonly RoundedButton _refreshButton = new();
    private readonly RoundedButton _floatingToggleButton = new();
    private readonly Label _floatingStateLabel = new();

    private readonly TextBox _displayNameBox = new();
    private readonly TextBox _baseUrlBox = new();
    private readonly TextBox _tokenBox = new();
    private readonly TextBox _userIdBox = new();
    private readonly NumericUpDown _timeoutBox = new();
    private readonly NumericUpDown _intervalBox = new();
    private readonly NumericUpDown _divisorBox = new();
    private readonly NumericUpDown _lowBalanceThresholdBox = new();
    private readonly NumericUpDown _mediumBalanceThresholdBox = new();
    private readonly TextBox _unitBox = new();
    private readonly CheckBox _showFloatingBox = new();
    private readonly CheckBox _showFloatingUsageBox = new();
    private readonly TrackBar _floatingBackgroundOpacityBar = new();
    private readonly Label _floatingBackgroundOpacityLabel = new();
    private readonly TrackBar _floatingTextOpacityBar = new();
    private readonly Label _floatingTextOpacityLabel = new();
    private readonly ComboBox _floatingThemePresetBox = new();
    private readonly RoundedButton _floatingBackgroundColorButton = new();
    private readonly RoundedButton _floatingPrimaryTextColorButton = new();
    private readonly RoundedButton _floatingAccentColorButton = new();
    private readonly RoundedButton _floatingSecondaryTextColorButton = new();
    private readonly CheckBox _launchAtStartupBox = new();
    private readonly CheckBox _startMinimizedBox = new();

    private AppConfig _config;
    private bool _allowExit;
    private bool _refreshing;
    private bool _populatingSettings;
    private bool _updatingThemeControls;
    private Color _floatingBackgroundColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultBackgroundColor,
        FloatingThemes.DefaultBackgroundColor);
    private Color _floatingPrimaryTextColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultPrimaryTextColor,
        FloatingThemes.DefaultPrimaryTextColor);
    private Color _floatingAccentColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultAccentColor,
        FloatingThemes.DefaultAccentColor);
    private Color _floatingSecondaryTextColor = FloatingThemes.ParseColor(
        FloatingThemes.DefaultSecondaryTextColor,
        FloatingThemes.DefaultSecondaryTextColor);

    public MainForm()
    {
        _config = _configStore.Load();
        _applicationIcon = LoadApplicationIcon();

        Text = "newAPIHelper";
        Icon = _applicationIcon;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(760, 620);
        ClientSize = new Size(860, 690);
        BackColor = UiPalette.Canvas;
        Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        BuildInterface();

        _floatingForm = new FloatingQuotaForm(_config);
        _floatingForm.RefreshRequested += async (_, _) => await RefreshAsync();
        _floatingForm.OpenDashboardRequested += (_, _) => ShowFromTray();
        _floatingForm.HideRequested += (_, _) => SetFloatingVisibility(false, true);
        _floatingForm.PositionCommitted += (_, point) => SaveFloatingPosition(point);

        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("打开主面板", null, (_, _) => ShowFromTray());
        _floatingTrayItem = new ToolStripMenuItem("显示悬浮窗", null, (_, _) => SetFloatingVisibility(!_floatingForm.Visible, true))
        {
            Checked = _config.ShowFloatingWindow
        };
        trayMenu.Items.Add(_floatingTrayItem);
        trayMenu.Items.Add("立即刷新", null, async (_, _) => await RefreshAsync());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("退出", null, (_, _) => ExitApplication());

        _trayIcon = new NotifyIcon
        {
            Icon = _applicationIcon,
            Text = "newAPIHelper",
            Visible = false,
            ContextMenuStrip = trayMenu
        };
        _trayIcon.DoubleClick += (_, _) => ShowFromTray();

        PopulateSettings();
        ConfigureRefreshTimer();

        _refreshTimer.Tick += async (_, _) => await RefreshAsync(false);
        Shown += async (_, _) =>
        {
            _trayIcon.Visible = true;
            if (_config.ShowFloatingWindow) SetFloatingVisibility(true, false);
            if (_config.StartMinimized) Hide();
            await RefreshAsync(false);
        };
        FormClosing += OnFormClosing;
    }

    private void BuildInterface()
    {
        SuspendLayout();

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 100,
            BackColor = UiPalette.Surface,
            Padding = new Padding(30, 14, 30, 10)
        };
        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));

        var titleLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        titleLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        titleLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var title = new Label
        {
            Dock = DockStyle.Fill,
            Text = "newAPIHelper",
            ForeColor = UiPalette.Text,
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        var subtitle = new Label
        {
            Dock = DockStyle.Fill,
            Text = "额度常驻桌面，查询清楚，不打断工作",
            ForeColor = UiPalette.TextMuted,
            Font = new Font(Font.FontFamily, 9F),
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(2, 0, 0, 0)
        };
        titleLayout.Controls.Add(title, 0, 0);
        titleLayout.Controls.Add(subtitle, 0, 1);

        var headerStatus = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(24, 24, 0, 0),
            Margin = Padding.Empty
        };
        _headerStatusDot.Margin = new Padding(0, 7, 7, 0);
        _headerStatusLabel.Size = new Size(160, 26);
        _headerStatusLabel.Text = "等待首次查询";
        _headerStatusLabel.ForeColor = UiPalette.TextMuted;
        _headerStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _headerStatusLabel.AutoEllipsis = true;
        _headerStatusLabel.Margin = Padding.Empty;
        headerStatus.Controls.Add(_headerStatusDot);
        headerStatus.Controls.Add(_headerStatusLabel);

        headerLayout.Controls.Add(titleLayout, 0, 0);
        headerLayout.Controls.Add(headerStatus, 1, 0);
        header.Controls.Add(headerLayout);

        var nav = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = UiPalette.Surface
        };
        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(26, 7, 0, 7),
            BackColor = Color.Transparent
        };
        _overviewNavButton.Text = "额度概览";
        _overviewNavButton.Size = new Size(112, 38);
        _overviewNavButton.Margin = new Padding(0, 0, 8, 0);
        _overviewNavButton.Click += (_, _) => ShowPage(false);
        _settingsNavButton.Text = "查询设置";
        _settingsNavButton.Size = new Size(112, 38);
        _settingsNavButton.Margin = Padding.Empty;
        _settingsNavButton.Click += (_, _) => ShowPage(true);
        navFlow.Controls.Add(_overviewNavButton);
        navFlow.Controls.Add(_settingsNavButton);
        nav.Controls.Add(navFlow);
        nav.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiPalette.Border });

        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BackColor = UiPalette.Canvas;
        _overviewPage.Dock = DockStyle.Fill;
        _settingsPage.Dock = DockStyle.Fill;
        BuildOverviewPage();
        BuildSettingsPage();
        _contentHost.Controls.Add(_settingsPage);
        _contentHost.Controls.Add(_overviewPage);

        Controls.Add(_contentHost);
        Controls.Add(nav);
        Controls.Add(header);
        ShowPage(false);
        ResumeLayout(true);
    }

    private void BuildOverviewPage()
    {
        _overviewPage.BackColor = UiPalette.Canvas;
        _overviewPage.Padding = new Padding(28, 26, 28, 24);

        var quotaCard = new RoundedPanel
        {
            Dock = DockStyle.Top,
            Height = 260,
            CornerRadius = 14,
            BackColor = UiPalette.Surface,
            Padding = new Padding(24)
        };
        var quotaLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        quotaLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        quotaLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));

        var metricPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(10, 8, 28, 4)
        };
        var metricLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        metricLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        metricLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        metricLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        metricLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        metricLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _planLabel.Text = "newAPI";
        _planLabel.Dock = DockStyle.Fill;
        _planLabel.Font = new Font(Font.FontFamily, 13F, FontStyle.Bold);
        _planLabel.ForeColor = UiPalette.Text;
        _planLabel.TextAlign = ContentAlignment.MiddleLeft;
        _planLabel.AutoEllipsis = true;

        var metricTitle = new Label
        {
            Text = "剩余额度",
            Dock = DockStyle.Fill,
            ForeColor = UiPalette.TextMuted,
            TextAlign = ContentAlignment.BottomLeft
        };
        _remainingLabel.Text = "--";
        _remainingLabel.Dock = DockStyle.Fill;
        _remainingLabel.Font = new Font("Segoe UI", 28F, FontStyle.Bold);
        _remainingLabel.ForeColor = UiPalette.Text;
        _remainingLabel.TextAlign = ContentAlignment.MiddleLeft;
        _remainingLabel.AutoEllipsis = true;
        _usageLabel.Text = "已用 -- / 总额 --";
        _usageLabel.Dock = DockStyle.Fill;
        _usageLabel.ForeColor = UiPalette.TextMuted;
        _usageLabel.TextAlign = ContentAlignment.MiddleLeft;
        _usageLabel.AutoEllipsis = true;
        _updatedLabel.Text = "尚未更新";
        _updatedLabel.Dock = DockStyle.Fill;
        _updatedLabel.ForeColor = UiPalette.TextFaint;
        _updatedLabel.Font = new Font(Font.FontFamily, 8.5F);
        _updatedLabel.TextAlign = ContentAlignment.TopLeft;
        _updatedLabel.AutoEllipsis = true;

        metricLayout.Controls.Add(_planLabel, 0, 0);
        metricLayout.Controls.Add(metricTitle, 0, 1);
        metricLayout.Controls.Add(_remainingLabel, 0, 2);
        metricLayout.Controls.Add(_usageLabel, 0, 3);
        metricLayout.Controls.Add(_updatedLabel, 0, 4);
        metricPanel.Controls.Add(metricLayout);

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(8, 22, 0, 10),
            BackColor = Color.Transparent
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        StylePrimaryButton(_refreshButton);
        _refreshButton.Text = "立即刷新";
        _refreshButton.Dock = DockStyle.Fill;
        _refreshButton.Margin = Padding.Empty;
        _refreshButton.Click += async (_, _) => await RefreshAsync();
        StyleSecondaryButton(_floatingToggleButton);
        _floatingToggleButton.Dock = DockStyle.Fill;
        _floatingToggleButton.Margin = Padding.Empty;
        _floatingToggleButton.Click += (_, _) => SetFloatingVisibility(!_floatingForm.Visible, true);
        var settingsButton = new RoundedButton { Text = "打开设置", Dock = DockStyle.Fill, Margin = Padding.Empty };
        StyleQuietButton(settingsButton);
        settingsButton.Click += (_, _) => ShowPage(true);
        actions.Controls.Add(_refreshButton, 0, 0);
        actions.Controls.Add(_floatingToggleButton, 0, 2);
        actions.Controls.Add(settingsButton, 0, 4);

        quotaLayout.Controls.Add(metricPanel, 0, 0);
        quotaLayout.Controls.Add(actions, 1, 0);
        quotaCard.Controls.Add(quotaLayout);

        var below = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = UiPalette.Canvas,
            Padding = new Padding(4, 28, 4, 0)
        };
        below.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        below.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        below.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        below.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        below.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        below.Controls.Add(CreateSectionLabel("悬浮窗"), 0, 0);
        below.Controls.Add(CreateSectionLabel("自动更新"), 1, 0);
        _floatingStateLabel.Dock = DockStyle.Fill;
        _floatingStateLabel.Text = "悬浮窗会保持置顶，可在设置中调整显示内容。";
        _floatingStateLabel.ForeColor = UiPalette.TextMuted;
        _floatingStateLabel.AutoEllipsis = true;
        _floatingStateLabel.Margin = new Padding(0, 0, 28, 0);
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Text = "等待查询";
        _statusLabel.ForeColor = UiPalette.TextMuted;
        _statusLabel.AutoEllipsis = true;
        _statusLabel.Margin = new Padding(16, 0, 0, 0);
        below.Controls.Add(_floatingStateLabel, 0, 1);
        below.Controls.Add(_statusLabel, 1, 1);

        var floatingHint = new Label
        {
            Dock = DockStyle.Fill,
            Text = "拖动悬浮窗即可记住位置；关闭按钮只隐藏，不退出程序。",
            ForeColor = UiPalette.TextFaint,
            Font = new Font(Font.FontFamily, 8.5F),
            Margin = new Padding(0, 0, 28, 0)
        };
        var refreshHint = new Label
        {
            Dock = DockStyle.Fill,
            Text = "自动查询间隔为 0 时，只在手动刷新时请求接口。",
            ForeColor = UiPalette.TextFaint,
            Font = new Font(Font.FontFamily, 8.5F),
            Margin = new Padding(16, 0, 0, 0)
        };
        below.Controls.Add(floatingHint, 0, 2);
        below.Controls.Add(refreshHint, 1, 2);

        _overviewPage.Controls.Add(below);
        _overviewPage.Controls.Add(quotaCard);
    }

    private void BuildSettingsPage()
    {
        _settingsPage.BackColor = UiPalette.Canvas;
        _settingsPage.Padding = new Padding(28, 24, 28, 24);

        var surface = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = 14,
            Padding = new Padding(24),
            BackColor = UiPalette.Surface
        };
        _settingsScroll.Dock = DockStyle.Fill;
        _settingsScroll.AutoScroll = true;
        _settingsScroll.BackColor = UiPalette.Surface;
        _settingsScroll.TabStop = false;
        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            ColumnCount = 2,
            BackColor = UiPalette.Surface,
            Padding = new Padding(2, 0, 12, 10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 174));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        ConfigureTextBox(_displayNameBox);
        ConfigureTextBox(_baseUrlBox);
        ConfigureTextBox(_tokenBox);
        _tokenBox.UseSystemPasswordChar = true;
        ConfigureTextBox(_userIdBox);
        ConfigureNumberBox(_timeoutBox, 1, 120);
        ConfigureNumberBox(_intervalBox, 0, 1440);
        ConfigureNumberBox(_divisorBox, 1, decimal.MaxValue);
        _divisorBox.DecimalPlaces = 0;
        _divisorBox.Increment = 1000;
        ConfigureNumberBox(_lowBalanceThresholdBox, 0, decimal.MaxValue);
        _lowBalanceThresholdBox.DecimalPlaces = 2;
        _lowBalanceThresholdBox.Increment = 1;
        ConfigureNumberBox(_mediumBalanceThresholdBox, 0, decimal.MaxValue);
        _mediumBalanceThresholdBox.DecimalPlaces = 2;
        _mediumBalanceThresholdBox.Increment = 1;
        ConfigureTextBox(_unitBox);

        AddSectionTitle(layout, 0, "查询与身份");
        AddSettingRow(layout, 1, "悬浮窗名称", _displayNameBox);
        AddSettingRow(layout, 2, "请求地址", _baseUrlBox);

        var tokenPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        tokenPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tokenPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        tokenPanel.Controls.Add(_tokenBox, 0, 0);
        var revealButton = new RoundedButton { Text = "显示", Dock = DockStyle.Fill, Margin = new Padding(8, 4, 0, 4) };
        StyleSecondaryButton(revealButton);
        revealButton.Click += (_, _) =>
        {
            _tokenBox.UseSystemPasswordChar = !_tokenBox.UseSystemPasswordChar;
            revealButton.Text = _tokenBox.UseSystemPasswordChar ? "显示" : "隐藏";
        };
        tokenPanel.Controls.Add(revealButton, 1, 0);
        AddSettingRow(layout, 3, "访问令牌", tokenPanel);
        AddSettingRow(layout, 4, "用户 ID", _userIdBox);
        AddSettingRow(layout, 5, "超时时间（秒）", _timeoutBox);
        AddSettingRow(layout, 6, "自动查询（分钟）", _intervalBox);
        AddSettingRow(layout, 7, "额度换算除数", _divisorBox);
        AddSettingRow(layout, 8, "显示单位", _unitBox);
        AddHint(layout, 9, "请求固定发送到 /api/user/self。自动查询设为 0 时关闭定时刷新；访问令牌只保存在 Windows 凭据管理器。");

        AddSectionTitle(layout, 10, "额度提醒");
        AddSettingRow(layout, 11, "低额度", _lowBalanceThresholdBox);
        AddSettingRow(layout, 12, "中额度", _mediumBalanceThresholdBox);
        AddHint(layout, 13, "剩余金额低于低额度显示红色；低额度至中额度（含边界）显示黄色；高于中额度显示绿色。默认 $10 和 $50。");

        AddSectionTitle(layout, 14, "悬浮窗");
        ConfigureCheckBox(_showFloatingBox, "显示置顶悬浮窗");
        AddFullWidthControl(layout, 15, _showFloatingBox, 42);
        ConfigureCheckBox(_showFloatingUsageBox, "显示“已用 / 总额”一行（默认隐藏）");
        AddFullWidthControl(layout, 16, _showFloatingUsageBox, 42);

        ConfigureOpacitySlider(_floatingBackgroundOpacityBar, _floatingBackgroundOpacityLabel, 35);
        AddSettingRow(layout, 17, "背景透明度", CreateOpacityPanel(_floatingBackgroundOpacityBar, _floatingBackgroundOpacityLabel));
        ConfigureOpacitySlider(_floatingTextOpacityBar, _floatingTextOpacityLabel, 50);
        AddSettingRow(layout, 18, "文字透明度", CreateOpacityPanel(_floatingTextOpacityBar, _floatingTextOpacityLabel));

        AddSectionTitle(layout, 19, "悬浮窗配色");
        ConfigureThemePresetBox();
        AddSettingRow(layout, 20, "预设风格", _floatingThemePresetBox);
        ConfigureColorButton(_floatingBackgroundColorButton);
        ConfigureColorButton(_floatingPrimaryTextColorButton);
        ConfigureColorButton(_floatingAccentColorButton);
        ConfigureColorButton(_floatingSecondaryTextColorButton);
        AddSettingRow(layout, 21, "背景颜色", _floatingBackgroundColorButton);
        AddSettingRow(layout, 22, "主要文字颜色", _floatingPrimaryTextColorButton);
        AddSettingRow(layout, 23, "辅助元素颜色", _floatingAccentColorButton);
        AddSettingRow(layout, 24, "次要文字颜色", _floatingSecondaryTextColorButton);
        AddHint(layout, 25, "选择预设后仍可单独调整任意颜色；手动选色会自动切换为“自定义”。");

        AddSectionTitle(layout, 26, "启动行为");
        ConfigureCheckBox(_launchAtStartupBox, "开机时启动 newAPIHelper");
        AddFullWidthControl(layout, 27, _launchAtStartupBox, 40);
        ConfigureCheckBox(_startMinimizedBox, "启动后隐藏主面板，仅保留托盘和悬浮窗");
        AddFullWidthControl(layout, 28, _startMinimizedBox, 46);

        var buttonPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Margin = new Padding(0, 8, 0, 0)
        };
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var saveButton = new RoundedButton { Text = "保存并应用", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        StylePrimaryButton(saveButton);
        saveButton.Click += async (_, _) => await SaveSettingsAsync();
        var folderButton = new RoundedButton { Text = "打开配置目录", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        StyleSecondaryButton(folderButton);
        folderButton.Click += (_, _) => OpenConfigDirectory();
        buttonPanel.Controls.Add(saveButton, 0, 0);
        buttonPanel.Controls.Add(folderButton, 1, 0);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.Controls.Add(buttonPanel, 0, 29);
        layout.SetColumnSpan(buttonPanel, 2);

        _displayNameBox.TextChanged += (_, _) => PreviewFloatingAppearance();
        _lowBalanceThresholdBox.ValueChanged += (_, _) => PreviewFloatingAppearance();
        _mediumBalanceThresholdBox.ValueChanged += (_, _) => PreviewFloatingAppearance();
        _showFloatingUsageBox.CheckedChanged += (_, _) => PreviewFloatingAppearance();
        _floatingBackgroundOpacityBar.Scroll += (_, _) => PreviewFloatingAppearance();
        _floatingTextOpacityBar.Scroll += (_, _) => PreviewFloatingAppearance();
        _floatingThemePresetBox.SelectedIndexChanged += (_, _) => ApplySelectedFloatingTheme();
        _floatingBackgroundColorButton.Click += (_, _) => PickFloatingColor(
            _floatingBackgroundColorButton,
            () => _floatingBackgroundColor,
            color => _floatingBackgroundColor = color);
        _floatingPrimaryTextColorButton.Click += (_, _) => PickFloatingColor(
            _floatingPrimaryTextColorButton,
            () => _floatingPrimaryTextColor,
            color => _floatingPrimaryTextColor = color);
        _floatingAccentColorButton.Click += (_, _) => PickFloatingColor(
            _floatingAccentColorButton,
            () => _floatingAccentColor,
            color => _floatingAccentColor = color);
        _floatingSecondaryTextColorButton.Click += (_, _) => PickFloatingColor(
            _floatingSecondaryTextColorButton,
            () => _floatingSecondaryTextColor,
            color => _floatingSecondaryTextColor = color);

        _settingsScroll.Controls.Add(layout);
        surface.Controls.Add(_settingsScroll);
        _settingsPage.Controls.Add(surface);
    }

    private void ShowPage(bool settings)
    {
        _settingsPage.Visible = settings;
        _overviewPage.Visible = !settings;
        var activeBack = Color.FromArgb(231, 247, 247);
        _overviewNavButton.NormalBackColor = settings ? UiPalette.Surface : activeBack;
        _overviewNavButton.HoverBackColor = settings ? UiPalette.SurfaceMuted : activeBack;
        _overviewNavButton.BorderColor = Color.Transparent;
        _overviewNavButton.ForeColor = settings ? UiPalette.TextMuted : UiPalette.AccentDark;
        _settingsNavButton.NormalBackColor = settings ? activeBack : UiPalette.Surface;
        _settingsNavButton.HoverBackColor = settings ? activeBack : UiPalette.SurfaceMuted;
        _settingsNavButton.BorderColor = Color.Transparent;
        _settingsNavButton.ForeColor = settings ? UiPalette.AccentDark : UiPalette.TextMuted;
        _overviewNavButton.Invalidate();
        _settingsNavButton.Invalidate();
        if (settings)
        {
            _settingsPage.BringToFront();
            BeginInvoke(new Action(() => _settingsScroll.AutoScrollPosition = Point.Empty));
        }
        else
        {
            _overviewPage.BringToFront();
        }
    }

    private static Label CreateSectionLabel(string text)
    {
        return new Label
        {
            Dock = DockStyle.Fill,
            Text = text,
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            ForeColor = UiPalette.Text,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static void StylePrimaryButton(RoundedButton button)
    {
        button.NormalBackColor = UiPalette.Blue;
        button.HoverBackColor = Color.FromArgb(27, 105, 201);
        button.PressedBackColor = Color.FromArgb(20, 90, 176);
        button.BorderColor = Color.Transparent;
        button.ForeColor = Color.White;
        button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
    }

    private static void StyleSecondaryButton(RoundedButton button)
    {
        button.NormalBackColor = UiPalette.Surface;
        button.HoverBackColor = UiPalette.SurfaceMuted;
        button.PressedBackColor = Color.FromArgb(232, 236, 239);
        button.BorderColor = UiPalette.Border;
        button.ForeColor = UiPalette.Text;
        button.Font = new Font("Microsoft YaHei UI", 9F);
    }

    private static void StyleQuietButton(RoundedButton button)
    {
        button.NormalBackColor = Color.Transparent;
        button.HoverBackColor = UiPalette.SurfaceMuted;
        button.PressedBackColor = Color.FromArgb(232, 236, 239);
        button.BorderColor = Color.Transparent;
        button.ForeColor = UiPalette.TextMuted;
        button.Font = new Font("Microsoft YaHei UI", 9F);
    }

    private static void ConfigureTextBox(TextBox box)
    {
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(3, 7, 3, 7);
        box.BorderStyle = BorderStyle.FixedSingle;
        box.BackColor = Color.White;
        box.ForeColor = UiPalette.Text;
    }

    private static void ConfigureNumberBox(NumericUpDown box, decimal minimum, decimal maximum)
    {
        box.Minimum = minimum;
        box.Maximum = maximum;
        box.Dock = DockStyle.Left;
        box.Width = 180;
        box.Margin = new Padding(3, 7, 3, 7);
        box.BorderStyle = BorderStyle.FixedSingle;
        box.BackColor = Color.White;
        box.ForeColor = UiPalette.Text;
    }

    private static void ConfigureCheckBox(CheckBox box, string text)
    {
        box.Text = text;
        box.AutoSize = true;
        box.ForeColor = UiPalette.Text;
        box.Margin = new Padding(3, 8, 3, 4);
    }

    private static void ConfigureOpacitySlider(TrackBar bar, Label label, int minimum)
    {
        bar.Minimum = minimum;
        bar.Maximum = 100;
        bar.TickFrequency = 5;
        bar.Dock = DockStyle.Fill;
        bar.Margin = new Padding(0, 1, 10, 0);
        label.Dock = DockStyle.Fill;
        label.AutoSize = false;
        label.AutoEllipsis = true;
        label.MinimumSize = new Size(64, 0);
        label.TextAlign = ContentAlignment.MiddleRight;
        label.ForeColor = UiPalette.TextMuted;
    }

    private static TableLayoutPanel CreateOpacityPanel(TrackBar bar, Label label)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        panel.Controls.Add(bar, 0, 0);
        panel.Controls.Add(label, 1, 0);
        return panel;
    }

    private void ConfigureThemePresetBox()
    {
        _floatingThemePresetBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _floatingThemePresetBox.Dock = DockStyle.Left;
        _floatingThemePresetBox.Width = 220;
        _floatingThemePresetBox.Margin = new Padding(3, 7, 3, 7);
        _floatingThemePresetBox.BackColor = Color.White;
        _floatingThemePresetBox.ForeColor = UiPalette.Text;
        _floatingThemePresetBox.DisplayMember = nameof(FloatingTheme.Name);
        _floatingThemePresetBox.Items.AddRange(FloatingThemes.Choices.Cast<object>().ToArray());
    }

    private static void ConfigureColorButton(RoundedButton button)
    {
        button.Dock = DockStyle.Left;
        button.Width = 180;
        button.Margin = new Padding(3, 7, 3, 7);
        button.CornerRadius = 7;
        button.Font = new Font("Cascadia Mono", 9F, FontStyle.Bold);
    }

    private void ApplySelectedFloatingTheme()
    {
        if (_populatingSettings || _updatingThemeControls) return;
        if (_floatingThemePresetBox.SelectedItem is not FloatingTheme theme || theme.Id == FloatingThemes.CustomId) return;

        SetFloatingThemeColors(theme);
        UpdateFloatingColorButtons();
        PreviewFloatingAppearance();
    }

    private void PickFloatingColor(RoundedButton button, Func<Color> readColor, Action<Color> writeColor)
    {
        using var dialog = new ColorDialog
        {
            Color = readColor(),
            AnyColor = true,
            FullOpen = true,
            SolidColorOnly = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        writeColor(dialog.Color);
        _updatingThemeControls = true;
        try
        {
            SelectFloatingTheme(FloatingThemes.ResolvePresetId(
                FloatingThemes.ToHex(_floatingBackgroundColor),
                FloatingThemes.ToHex(_floatingPrimaryTextColor),
                FloatingThemes.ToHex(_floatingAccentColor),
                FloatingThemes.ToHex(_floatingSecondaryTextColor)));
        }
        finally
        {
            _updatingThemeControls = false;
        }
        UpdateFloatingColorButton(button, dialog.Color);
        PreviewFloatingAppearance();
    }

    private void SetFloatingThemeColors(FloatingTheme theme)
    {
        _floatingBackgroundColor = FloatingThemes.ParseColor(theme.BackgroundColor, FloatingThemes.DefaultBackgroundColor);
        _floatingPrimaryTextColor = FloatingThemes.ParseColor(theme.PrimaryTextColor, FloatingThemes.DefaultPrimaryTextColor);
        _floatingAccentColor = FloatingThemes.ParseColor(theme.AccentColor, FloatingThemes.DefaultAccentColor);
        _floatingSecondaryTextColor = FloatingThemes.ParseColor(theme.SecondaryTextColor, FloatingThemes.DefaultSecondaryTextColor);
    }

    private void SelectFloatingTheme(string id)
    {
        for (var index = 0; index < _floatingThemePresetBox.Items.Count; index++)
        {
            if (_floatingThemePresetBox.Items[index] is not FloatingTheme theme || theme.Id != id) continue;
            _floatingThemePresetBox.SelectedIndex = index;
            return;
        }

        _floatingThemePresetBox.SelectedIndex = 0;
    }

    private string SelectedFloatingThemeId()
    {
        return _floatingThemePresetBox.SelectedItem is FloatingTheme theme
            ? theme.Id
            : FloatingThemes.CustomId;
    }

    private void UpdateFloatingColorButtons()
    {
        UpdateFloatingColorButton(_floatingBackgroundColorButton, _floatingBackgroundColor);
        UpdateFloatingColorButton(_floatingPrimaryTextColorButton, _floatingPrimaryTextColor);
        UpdateFloatingColorButton(_floatingAccentColorButton, _floatingAccentColor);
        UpdateFloatingColorButton(_floatingSecondaryTextColorButton, _floatingSecondaryTextColor);
    }

    private static void UpdateFloatingColorButton(RoundedButton button, Color color)
    {
        var isDark = RelativeLuminance(color) < 0.48F;
        var adjustment = isDark ? Color.White : Color.Black;
        button.Text = FloatingThemes.ToHex(color);
        button.NormalBackColor = color;
        button.HoverBackColor = BlendColor(color, adjustment, 0.08F);
        button.PressedBackColor = BlendColor(color, adjustment, 0.15F);
        button.BorderColor = BlendColor(color, adjustment, 0.26F);
        button.ForeColor = isDark ? Color.White : Color.FromArgb(24, 28, 32);
        button.Invalidate();
    }

    private static Color BlendColor(Color source, Color target, float amount)
    {
        var weight = Math.Clamp(amount, 0F, 1F);
        return Color.FromArgb(
            (int)Math.Round(source.R + (target.R - source.R) * weight),
            (int)Math.Round(source.G + (target.G - source.G) * weight),
            (int)Math.Round(source.B + (target.B - source.B) * weight));
    }

    private static float RelativeLuminance(Color color)
    {
        return (0.2126F * color.R + 0.7152F * color.G + 0.0722F * color.B) / 255F;
    }

    private static void AddSectionTitle(TableLayoutPanel layout, int row, string text)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var label = new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            ForeColor = UiPalette.Text,
            Margin = new Padding(0, 4, 0, 4)
        };
        layout.Controls.Add(label, 0, row);
        layout.SetColumnSpan(label, 2);
    }

    private static void AddSettingRow(TableLayoutPanel layout, int row, string labelText, Control control)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiPalette.TextMuted,
            Margin = Padding.Empty
        };
        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private static void AddFullWidthControl(TableLayoutPanel layout, int row, Control control, int height)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        layout.Controls.Add(control, 0, row);
        layout.SetColumnSpan(control, 2);
    }

    private static void AddHint(TableLayoutPanel layout, int row, string text)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        var hint = new Label
        {
            Dock = DockStyle.Fill,
            Text = text,
            ForeColor = UiPalette.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Margin = new Padding(0, 8, 0, 12),
            AutoEllipsis = true
        };
        layout.Controls.Add(hint, 0, row);
        layout.SetColumnSpan(hint, 2);
    }

    private void PopulateSettings()
    {
        _populatingSettings = true;
        try
        {
            _displayNameBox.Text = _config.DisplayName;
            _baseUrlBox.Text = _config.BaseUrl;
            _tokenBox.Text = _config.AccessToken;
            _userIdBox.Text = _config.UserId;
            _timeoutBox.Value = _config.TimeoutSeconds;
            _intervalBox.Value = _config.RefreshIntervalMinutes;
            _divisorBox.Value = Math.Clamp(_config.QuotaDivisor, _divisorBox.Minimum, _divisorBox.Maximum);
            _lowBalanceThresholdBox.Value = Math.Clamp(_config.LowBalanceThreshold, _lowBalanceThresholdBox.Minimum, _lowBalanceThresholdBox.Maximum);
            _mediumBalanceThresholdBox.Value = Math.Clamp(_config.MediumBalanceThreshold, _mediumBalanceThresholdBox.Minimum, _mediumBalanceThresholdBox.Maximum);
            _unitBox.Text = _config.Unit;
            _showFloatingBox.Checked = _config.ShowFloatingWindow;
            _showFloatingUsageBox.Checked = _config.FloatingShowUsageLine;
            _floatingBackgroundOpacityBar.Value = Math.Clamp(_config.FloatingBackgroundOpacityPercent, _floatingBackgroundOpacityBar.Minimum, _floatingBackgroundOpacityBar.Maximum);
            _floatingTextOpacityBar.Value = Math.Clamp(_config.FloatingTextOpacityPercent, _floatingTextOpacityBar.Minimum, _floatingTextOpacityBar.Maximum);
            _floatingBackgroundOpacityLabel.Text = $"{_floatingBackgroundOpacityBar.Value}%";
            _floatingTextOpacityLabel.Text = $"{_floatingTextOpacityBar.Value}%";
            _floatingBackgroundColor = FloatingThemes.ParseColor(
                _config.FloatingBackgroundColor,
                FloatingThemes.DefaultBackgroundColor);
            _floatingPrimaryTextColor = FloatingThemes.ParseColor(
                _config.FloatingPrimaryTextColor,
                FloatingThemes.DefaultPrimaryTextColor);
            _floatingAccentColor = FloatingThemes.ParseColor(
                _config.FloatingAccentColor,
                FloatingThemes.DefaultAccentColor);
            _floatingSecondaryTextColor = FloatingThemes.ParseColor(
                _config.FloatingSecondaryTextColor,
                FloatingThemes.DefaultSecondaryTextColor);
            SelectFloatingTheme(_config.FloatingThemePreset);
            UpdateFloatingColorButtons();
            _launchAtStartupBox.Checked = _config.LaunchAtStartup;
            _startMinimizedBox.Checked = _config.StartMinimized;
            _planLabel.Text = _config.DisplayName;
        }
        finally
        {
            _populatingSettings = false;
        }

        UpdateFloatingUi();
    }

    private AppConfig ReadSettings()
    {
        return new AppConfig
        {
            DisplayName = _displayNameBox.Text,
            BaseUrl = _baseUrlBox.Text,
            AccessToken = _tokenBox.Text,
            UserId = _userIdBox.Text,
            TimeoutSeconds = Decimal.ToInt32(_timeoutBox.Value),
            RefreshIntervalMinutes = Decimal.ToInt32(_intervalBox.Value),
            QuotaDivisor = _divisorBox.Value,
            LowBalanceThreshold = _lowBalanceThresholdBox.Value,
            MediumBalanceThreshold = _mediumBalanceThresholdBox.Value,
            Unit = _unitBox.Text,
            LaunchAtStartup = _launchAtStartupBox.Checked,
            StartMinimized = _startMinimizedBox.Checked,
            ShowFloatingWindow = _showFloatingBox.Checked,
            FloatingWindowOpacityPercent = _floatingBackgroundOpacityBar.Value,
            FloatingBackgroundOpacityPercent = _floatingBackgroundOpacityBar.Value,
            FloatingTextOpacityPercent = _floatingTextOpacityBar.Value,
            FloatingShowUsageLine = _showFloatingUsageBox.Checked,
            FloatingThemePreset = SelectedFloatingThemeId(),
            FloatingBackgroundColor = FloatingThemes.ToHex(_floatingBackgroundColor),
            FloatingPrimaryTextColor = FloatingThemes.ToHex(_floatingPrimaryTextColor),
            FloatingAccentColor = FloatingThemes.ToHex(_floatingAccentColor),
            FloatingSecondaryTextColor = FloatingThemes.ToHex(_floatingSecondaryTextColor),
            FloatingWindowX = _config.FloatingWindowX,
            FloatingWindowY = _config.FloatingWindowY
        };
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            var next = ReadSettings();
            ConfigStore.Normalize(next);
            _ = QuotaClient.BuildEndpoint(next.BaseUrl);
            if (string.IsNullOrWhiteSpace(next.DisplayName)) next.DisplayName = "newAPI";
            if (string.IsNullOrWhiteSpace(next.UserId)) throw new InvalidOperationException("请填写用户 ID。");
            _configStore.Save(next);
            StartupService.SetEnabled(next.LaunchAtStartup);
            _config = next;
            PopulateSettings();
            _planLabel.Text = _config.DisplayName;
            ConfigureRefreshTimer();
            _floatingForm.ApplyOptions(_config);
            SetFloatingVisibility(_config.ShowFloatingWindow, false);
            ShowPage(false);
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "无法保存设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PreviewFloatingAppearance()
    {
        if (_populatingSettings) return;

        _floatingBackgroundOpacityLabel.Text = $"{_floatingBackgroundOpacityBar.Value}%";
        _floatingTextOpacityLabel.Text = $"{_floatingTextOpacityBar.Value}%";
        _config.DisplayName = string.IsNullOrWhiteSpace(_displayNameBox.Text) ? "newAPI" : _displayNameBox.Text.Trim();
        _config.LowBalanceThreshold = _lowBalanceThresholdBox.Value;
        _config.MediumBalanceThreshold = _mediumBalanceThresholdBox.Value;
        ConfigStore.Normalize(_config);
        _config.FloatingBackgroundOpacityPercent = _floatingBackgroundOpacityBar.Value;
        _config.FloatingWindowOpacityPercent = _floatingBackgroundOpacityBar.Value;
        _config.FloatingTextOpacityPercent = _floatingTextOpacityBar.Value;
        _config.FloatingShowUsageLine = _showFloatingUsageBox.Checked;
        _config.FloatingThemePreset = SelectedFloatingThemeId();
        _config.FloatingBackgroundColor = FloatingThemes.ToHex(_floatingBackgroundColor);
        _config.FloatingPrimaryTextColor = FloatingThemes.ToHex(_floatingPrimaryTextColor);
        _config.FloatingAccentColor = FloatingThemes.ToHex(_floatingAccentColor);
        _config.FloatingSecondaryTextColor = FloatingThemes.ToHex(_floatingSecondaryTextColor);
        _planLabel.Text = _config.DisplayName;
        _floatingForm.ApplyOptions(_config);
        UpdateFloatingUi();
    }

    private void ConfigureRefreshTimer()
    {
        _refreshTimer.Stop();
        if (_config.RefreshIntervalMinutes <= 0) return;
        _refreshTimer.Interval = checked(_config.RefreshIntervalMinutes * 60 * 1000);
        _refreshTimer.Start();
    }

    private async Task RefreshAsync(bool showDialogOnError = false)
    {
        if (_refreshing) return;
        _refreshing = true;
        _refreshButton.Enabled = false;
        _statusLabel.Text = "正在查询额度...";
        SetHeaderStatus("正在同步", UiPalette.Blue);
        _floatingForm.SetLoading();

        try
        {
            var snapshot = await _quotaClient.FetchAsync(_config, _lifetime.Token);
            ShowSnapshot(snapshot);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _statusLabel.Text = $"查询失败：{exception.Message}";
            _statusLabel.ForeColor = UiPalette.Critical;
            SetHeaderStatus("查询失败", UiPalette.Critical);
            _floatingForm.SetError(exception.Message);
            SetTrayText("newAPIHelper · 查询失败");
            if (showDialogOnError)
            {
                MessageBox.Show(this, exception.Message, "额度查询失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _refreshing = false;
            _refreshButton.Enabled = true;
        }
    }

    private void ShowSnapshot(QuotaSnapshot snapshot)
    {
        var remaining = FormatAmount(snapshot.Remaining, snapshot.Unit);
        var used = FormatAmount(snapshot.Used, snapshot.Unit);
        var total = FormatAmount(snapshot.Total, snapshot.Unit);
        var balanceColor = UiPalette.ForRemaining(
            snapshot.Remaining,
            _config.LowBalanceThreshold,
            _config.MediumBalanceThreshold);
        var balanceStatus = snapshot.Remaining < _config.LowBalanceThreshold
            ? "额度偏低"
            : snapshot.Remaining <= _config.MediumBalanceThreshold
                ? "额度注意"
                : "额度正常";

        _statusLabel.Text = _config.RefreshIntervalMinutes > 0
            ? $"额度已同步，下次按 {_config.RefreshIntervalMinutes} 分钟间隔更新。"
            : "额度已同步，当前仅手动刷新。";
        _statusLabel.ForeColor = UiPalette.TextMuted;
        _planLabel.Text = _config.DisplayName;
        _remainingLabel.Text = remaining;
        _remainingLabel.ForeColor = balanceColor;
        _usageLabel.Text = $"已用 {used} / 总额 {total}";
        _updatedLabel.Text = $"更新于 {snapshot.FetchedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss}";
        SetHeaderStatus(balanceStatus, balanceColor);
        _floatingForm.SetSnapshot(snapshot);
        SetTrayText($"{_config.DisplayName} · 剩余 {remaining}");
    }

    private void SetHeaderStatus(string text, Color color)
    {
        _headerStatusLabel.Text = text;
        _headerStatusLabel.ForeColor = color;
        _headerStatusDot.DotColor = color;
        _headerStatusDot.Invalidate();
    }

    private static string FormatAmount(decimal value, string unit)
    {
        return unit == "$" ? $"{unit}{value:N2}" : $"{value:N2} {unit}";
    }

    private void SetTrayText(string text)
    {
        _trayIcon.Text = text.Length <= 63 ? text : text[..63];
    }

    private void SetFloatingVisibility(bool visible, bool persist)
    {
        _config.ShowFloatingWindow = visible;
        _showFloatingBox.Checked = visible;
        if (visible)
        {
            _floatingForm.ApplyOptions(_config);
            _floatingForm.ShowSurface();
        }
        else
        {
            _floatingForm.HideSurface();
        }

        UpdateFloatingUi();
        if (persist) SaveUiPreferences();
    }

    private void UpdateFloatingUi()
    {
        var visible = _config.ShowFloatingWindow;
        _floatingToggleButton.Text = visible ? "隐藏悬浮窗" : "显示悬浮窗";
        var usage = _config.FloatingShowUsageLine ? "显示已用额度" : "隐藏已用额度";
        _floatingStateLabel.Text = visible
            ? $"已置顶 · 背景 {_config.FloatingBackgroundOpacityPercent}% · 文字 {_config.FloatingTextOpacityPercent}% · {usage}"
            : "悬浮窗已隐藏，可从主面板或系统托盘重新显示。";
        _floatingTrayItem.Checked = visible;
    }

    private void SaveFloatingPosition(Point point)
    {
        _config.FloatingWindowX = point.X;
        _config.FloatingWindowY = point.Y;
        SaveUiPreferences();
    }

    private void SaveUiPreferences()
    {
        try
        {
            _configStore.Save(_config);
        }
        catch
        {
            // A display preference should never interrupt quota monitoring.
        }
    }

    private void OpenConfigDirectory()
    {
        Directory.CreateDirectory(_configStore.ConfigDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = _configStore.ConfigDirectory,
            UseShellExecute = true
        });
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        ShowPage(false);
        Activate();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_allowExit || e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        Hide();
    }

    private void ExitApplication()
    {
        _allowExit = true;
        _lifetime.Cancel();
        _refreshTimer.Stop();
        _trayIcon.Visible = false;
        _floatingForm.HideSurface();
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Dispose();
            _trayIcon.Dispose();
            _floatingForm.Dispose();
            _applicationIcon.Dispose();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Icon LoadApplicationIcon()
    {
        try
        {
            var executablePath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(executablePath))
            {
                using var extracted = Icon.ExtractAssociatedIcon(executablePath);
                if (extracted is not null) return (Icon)extracted.Clone();
            }
        }
        catch
        {
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}

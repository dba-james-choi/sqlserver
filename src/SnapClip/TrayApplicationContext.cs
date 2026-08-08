namespace SnapClip;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const int CaptureHotkeyId = 1;

    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _captureMenuItem;
    private readonly HotkeyWindow _hotkeyWindow;
    private readonly Icon _appIcon;

    private HotkeySettings _hotkeySettings;
    private CaptureOverlayForm? _activeOverlay;

    public TrayApplicationContext()
    {
        _hotkeySettings = HotkeySettings.Load();
        _appIcon = CreateTrayIcon();

        _hotkeyWindow = new HotkeyWindow();
        _hotkeyWindow.HotkeyPressed += OnHotkeyPressed;

        _captureMenuItem = new ToolStripMenuItem("캡처", null, (_, _) => StartCapture());

        var changeHotkeyMenuItem = new ToolStripMenuItem("단축키 변경...", null, (_, _) => ChangeHotkey());
        var exitMenuItem = new ToolStripMenuItem("종료", null, (_, _) => ExitThread());

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_captureMenuItem);
        contextMenu.Items.Add(changeHotkeyMenuItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(exitMenuItem);

        _trayIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "SnapClip",
            ContextMenuStrip = contextMenu,
            Visible = true,
        };
        _trayIcon.MouseClick += OnTrayIconMouseClick;

        UpdateCaptureMenuText();
        RegisterHotkey();
    }

    private void OnTrayIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            StartCapture();
        }
    }

    private void OnHotkeyPressed(int id)
    {
        if (id == CaptureHotkeyId)
        {
            StartCapture();
        }
    }

    private void StartCapture()
    {
        if (_activeOverlay is not null)
        {
            // 이미 캡처 모드 진행 중이면 무시
            return;
        }

        _activeOverlay = new CaptureOverlayForm();
        _activeOverlay.CaptureFinished += () => _activeOverlay = null;
        _activeOverlay.Show();
        _activeOverlay.Activate();
    }

    private void ChangeHotkey()
    {
        using var captureForm = new HotkeyCaptureForm(_hotkeySettings.ToDisplayString());
        if (captureForm.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        var newSettings = new HotkeySettings
        {
            Modifiers = captureForm.SelectedModifiers,
            Key = captureForm.SelectedKey,
        };

        _hotkeyWindow.UnregisterHotKey(CaptureHotkeyId);

        var previousSettings = _hotkeySettings;
        _hotkeySettings = newSettings;

        if (!RegisterHotkey())
        {
            MessageBox.Show(
                $"'{newSettings.ToDisplayString()}' 단축키를 등록하지 못했습니다. 다른 프로그램에서 이미 사용 중일 수 있습니다.",
                "SnapClip",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            _hotkeySettings = previousSettings;
            RegisterHotkey();
            return;
        }

        _hotkeySettings.Save();
        UpdateCaptureMenuText();
    }

    private bool RegisterHotkey()
    {
        var registered = _hotkeyWindow.RegisterHotKey(
            CaptureHotkeyId,
            _hotkeySettings.ToWin32Modifiers(),
            (uint)_hotkeySettings.Key);

        UpdateCaptureMenuText();
        return registered;
    }

    private void UpdateCaptureMenuText()
    {
        _captureMenuItem.Text = $"캡처 ({_hotkeySettings.ToDisplayString()})";
        _trayIcon.Text = $"SnapClip - {_hotkeySettings.ToDisplayString()}";
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bodyBrush = new SolidBrush(Color.FromArgb(255, 40, 40, 40));
            g.FillRectangle(bodyBrush, new Rectangle(2, 8, 28, 20));

            using var lensBrush = new SolidBrush(Color.FromArgb(255, 0, 174, 255));
            g.FillEllipse(lensBrush, 10, 12, 12, 12);

            using var viewfinderBrush = new SolidBrush(Color.FromArgb(255, 40, 40, 40));
            g.FillRectangle(viewfinderBrush, 11, 4, 10, 6);
        }

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    protected override void ExitThreadCore()
    {
        _hotkeyWindow.UnregisterHotKey(CaptureHotkeyId);
        _hotkeyWindow.Dispose();

        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();

        base.ExitThreadCore();
    }
}

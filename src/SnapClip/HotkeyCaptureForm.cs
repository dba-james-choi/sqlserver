namespace SnapClip;

/// <summary>
/// 사용자가 원하는 단축키 조합을 눌러서 등록할 수 있는 최소 UI.
/// </summary>
internal sealed class HotkeyCaptureForm : Form
{
    private readonly Label _instructionLabel;
    private readonly Label _currentComboLabel;

    public Keys SelectedModifiers { get; private set; } = Keys.None;
    public Keys SelectedKey { get; private set; } = Keys.None;

    public HotkeyCaptureForm(string currentDisplay)
    {
        Text = "SnapClip - 단축키 변경";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(320, 110);
        KeyPreview = true;
        TopMost = true;

        _instructionLabel = new Label
        {
            Text = "새 단축키 조합을 누르세요 (Ctrl/Alt/Shift + 키)",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 40,
        };

        _currentComboLabel = new Label
        {
            Text = $"현재: {currentDisplay}",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = SystemColors.GrayText,
        };

        var cancelButton = new Button
        {
            Text = "취소 (Esc)",
            DialogResult = DialogResult.Cancel,
            Dock = DockStyle.Bottom,
        };

        Controls.Add(cancelButton);
        Controls.Add(_currentComboLabel);
        Controls.Add(_instructionLabel);

        KeyDown += OnKeyDown;
        CancelButton = cancelButton;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        // 조합키 단독으로는 등록하지 않고, 실제 키가 눌릴 때까지 대기
        if (IsModifierOnly(e.KeyCode))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        var modifiers = e.Modifiers; // Control/Alt/Shift 조합
        if (modifiers == Keys.None)
        {
            _instructionLabel.Text = "Ctrl, Alt, Shift 중 하나 이상과 함께 눌러주세요";
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        SelectedModifiers = modifiers;
        SelectedKey = e.KeyCode;
        e.Handled = true;
        e.SuppressKeyPress = true;

        DialogResult = DialogResult.OK;
        Close();
    }

    private static bool IsModifierOnly(Keys key) =>
        key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin;
}

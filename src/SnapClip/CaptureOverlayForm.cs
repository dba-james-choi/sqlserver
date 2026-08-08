namespace SnapClip;

/// <summary>
/// 전체 가상화면을 덮는 반투명 오버레이. 드래그로 영역을 지정하면
/// 해당 영역을 캡처해서 클립보드에 이미지로 복사한다.
/// </summary>
internal sealed class CaptureOverlayForm : Form
{
    private static readonly Color SelectionBorderColor = Color.FromArgb(255, 0, 174, 255);

    private Point _startScreenPoint;
    private Rectangle _selectionScreenRect;
    private bool _isSelecting;

    public event Action? CaptureFinished;

    public CaptureOverlayForm()
    {
        var virtualScreen = SystemInformation.VirtualScreen;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = virtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        BackColor = Color.Black;
        Opacity = 0.25;
        Cursor = Cursors.Cross;
        KeyPreview = true;

        MouseDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseUp += OnMouseUp;
        KeyDown += OnKeyDown;
        Paint += OnPaint;
    }

    private void OnMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _isSelecting = true;
        _startScreenPoint = PointToScreen(e.Location);
        _selectionScreenRect = new Rectangle(_startScreenPoint, Size.Empty);
    }

    private void OnMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isSelecting)
        {
            return;
        }

        var current = PointToScreen(e.Location);
        _selectionScreenRect = NormalizeRectangle(_startScreenPoint, current);
        Invalidate();
    }

    private void OnMouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isSelecting || e.Button != MouseButtons.Left)
        {
            return;
        }

        _isSelecting = false;

        var rect = _selectionScreenRect;
        CloseOverlay();

        if (rect.Width > 0 && rect.Height > 0)
        {
            CaptureRegionToClipboard(rect);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            CloseOverlay();
        }
    }

    private void OnPaint(object? sender, PaintEventArgs e)
    {
        if (_selectionScreenRect.Width <= 0 || _selectionScreenRect.Height <= 0)
        {
            return;
        }

        var localRect = RectangleToClient(_selectionScreenRect);
        using var pen = new Pen(SelectionBorderColor, 2);
        e.Graphics.DrawRectangle(pen, localRect);
    }

    private static Rectangle NormalizeRectangle(Point a, Point b)
    {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        var width = Math.Abs(a.X - b.X);
        var height = Math.Abs(a.Y - b.Y);
        return new Rectangle(x, y, width, height);
    }

    private static void CaptureRegionToClipboard(Rectangle screenRect)
    {
        using var bitmap = new Bitmap(screenRect.Width, screenRect.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(screenRect.Location, Point.Empty, screenRect.Size);
        }

        Clipboard.SetImage(bitmap);
    }

    private void CloseOverlay()
    {
        // 캡처 직전에 오버레이를 먼저 숨겨서 화면을 가리지 않도록 한다.
        Hide();
        CaptureFinished?.Invoke();
        Close();
    }
}

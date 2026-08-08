namespace SnapClip;

/// <summary>
/// 메시지 전용 숨김 창. WM_HOTKEY 메시지를 받기 위한 용도로만 사용된다.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    public event Action<int>? HotkeyPressed;

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams());
    }

    public bool RegisterHotKey(int id, uint modifiers, uint virtualKey)
    {
        return NativeMethods.RegisterHotKey(Handle, id, modifiers | NativeMethods.MOD_NOREPEAT, virtualKey);
    }

    public void UnregisterHotKey(int id)
    {
        NativeMethods.UnregisterHotKey(Handle, id);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY)
        {
            HotkeyPressed?.Invoke(m.WParam.ToInt32());
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        DestroyHandle();
    }
}

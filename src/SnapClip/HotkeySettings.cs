using System.Text.Json;

namespace SnapClip;

/// <summary>
/// 캡처 단축키 설정 (Ctrl/Alt/Shift 조합 + 일반 키). 사용자가 트레이 메뉴에서 변경할 수 있다.
/// </summary>
internal sealed class HotkeySettings
{
    public Keys Modifiers { get; set; } = Keys.Control | Keys.Alt;
    public Keys Key { get; set; } = Keys.S;

    private static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SnapClip",
        "settings.json");

    public static HotkeySettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<HotkeySettings>(json);
                if (loaded is not null && loaded.Key != Keys.None)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // 설정 파일이 손상된 경우 기본값 사용
        }

        return new HotkeySettings();
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(SettingsFilePath)!;
        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(this);
        File.WriteAllText(SettingsFilePath, json);
    }

    public string ToDisplayString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(Keys.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(Keys.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(Keys.Shift)) parts.Add("Shift");
        parts.Add(Key.ToString());
        return string.Join("+", parts);
    }

    public uint ToWin32Modifiers()
    {
        uint mod = 0;
        if (Modifiers.HasFlag(Keys.Control)) mod |= NativeMethods.MOD_CONTROL;
        if (Modifiers.HasFlag(Keys.Alt)) mod |= NativeMethods.MOD_ALT;
        if (Modifiers.HasFlag(Keys.Shift)) mod |= NativeMethods.MOD_SHIFT;
        return mod;
    }
}

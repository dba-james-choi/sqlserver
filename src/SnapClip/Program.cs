namespace SnapClip;

internal static class Program
{
    private const string SingleInstanceMutexName = "SnapClip.SingleInstance.Mutex";

    [STAThread]
    private static void Main()
    {
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            // 이미 실행 중이면 조용히 종료 (트레이 아이콘 중복 방지)
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}

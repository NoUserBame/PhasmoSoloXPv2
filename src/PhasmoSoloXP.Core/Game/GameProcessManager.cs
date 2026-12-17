using System.Diagnostics;

namespace PhasmoSoloXP.Core.Game;

public sealed record GameProcessOption(int ProcessId, string ProcessName, string MainWindowTitle,
    bool IsPhasmophobia)
{
    public override string ToString() =>
        IsPhasmophobia
            ? $"Phasmophobia · {ProcessName} · PID {ProcessId}"
            : $"{ProcessName} · PID {ProcessId}";
}

public enum GameConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Lost
}

public sealed record GameConnectionStatus(
    GameConnectionState State,
    string ProcessName,
    int? ProcessId,
    string WindowTitle,
    string DiagnosticMessage);

public sealed class GameProcessManager
{
    private static readonly string[] PreferredNames =
        ["Phasmophobia.exe", "Phasmophobia"];

    public IReadOnlyList<GameProcessOption> FindProcesses()
    {
        var found = new List<GameProcessOption>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var name = process.ProcessName;
                var isMatch = PreferredNames.Any(preferred =>
                    name.Equals(preferred.Replace(".exe", "", StringComparison.OrdinalIgnoreCase),
                        StringComparison.OrdinalIgnoreCase));
                if (!isMatch)
                    continue;

                found.Add(new GameProcessOption(
                    process.Id,
                    process.ProcessName + ".exe",
                    SafeWindowTitle(process),
                    true));
            }
            catch (InvalidOperationException)
            {
                // Process exited between enumeration and inspection.
            }
            finally
            {
                process.Dispose();
            }
        }

        return found
            .OrderByDescending(process => process.IsPhasmophobia)
            .ThenBy(process => process.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(process => process.ProcessId)
            .ToArray();
    }

    public GameConnectionStatus Connect(GameProcessOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (option.ProcessId <= 0)
            return new GameConnectionStatus(
                GameConnectionState.Disconnected, "", null, "",
                "Некорректный PID процесса.");

        try
        {
            using var process = Process.GetProcessById(option.ProcessId);
            var title = SafeWindowTitle(process);
            if (process.HasExited)
                return new GameConnectionStatus(
                    GameConnectionState.Lost, option.ProcessName, option.ProcessId, title,
                    "Процесс завершился.");

            if (string.IsNullOrWhiteSpace(title))
                title = "Окно заголовка пока недоступно";

            return new GameConnectionStatus(
                GameConnectionState.Connected,
                process.ProcessName + ".exe",
                process.Id,
                title,
                "Подключено для определения окна и захвата видимой области.");
        }
        catch (ArgumentException)
        {
            return new GameConnectionStatus(
                GameConnectionState.Lost, option.ProcessName, option.ProcessId, "",
                "Процесс больше не существует.");
        }
        catch (InvalidOperationException)
        {
            return new GameConnectionStatus(
                GameConnectionState.Lost, option.ProcessName, option.ProcessId, "",
                "Связь с процессом потеряна.");
        }
    }

    public GameConnectionStatus Check(GameConnectionStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        if (status.State != GameConnectionState.Connected ||
            status.ProcessId is not { } processId)
            return status;

        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.HasExited)
                return status with
                {
                    State = GameConnectionState.Lost,
                    DiagnosticMessage = "Процесс Phasmophobia завершён."
                };
            if (process.MainWindowHandle == IntPtr.Zero)
                return status with
                {
                    State = GameConnectionState.Lost,
                    DiagnosticMessage = "Окно Phasmophobia потеряно."
                };
            return status with
            {
                State = GameConnectionState.Connected,
                WindowTitle = SafeWindowTitle(process),
                DiagnosticMessage = "Окно доступно."
            };
        }
        catch (ArgumentException)
        {
            return status with
            {
                State = GameConnectionState.Lost,
                DiagnosticMessage = "Процесс Phasmophobia больше не существует."
            };
        }
    }

    private static string SafeWindowTitle(Process process)
    {
        try
        {
            return process.MainWindowHandle == IntPtr.Zero
                ? ""
                : process.MainWindowTitle;
        }
        catch (InvalidOperationException)
        {
            return "";
        }
    }
}

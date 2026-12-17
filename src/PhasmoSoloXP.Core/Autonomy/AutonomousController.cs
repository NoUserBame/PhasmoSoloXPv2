namespace PhasmoSoloXP.Core.Autonomy;

public enum AutonomyMode
{
    Manual,
    Assisted,
    Autonomous
}

public enum ControllerStatus
{
    Stopped,
    Running,
    Paused,
    Blocked,
    EmergencyStopped
}

public enum ObservedGamePhase
{
    Unknown,
    MainMenu,
    ContractSelection,
    Investigation,
    Journal,
    Results
}

public sealed record GameStateObservation(
    ObservedGamePhase Phase,
    double Confidence,
    bool GameIsForeground,
    bool UserConfirmed,
    DateTimeOffset ObservedAt);

public sealed record ControllerResult(
    ControllerStatus Status,
    string Message,
    DateTimeOffset At);

public sealed class AutonomousController(TimeSpan? maximumObservationAge = null)
{
    private readonly TimeSpan _maximumObservationAge = maximumObservationAge ?? TimeSpan.FromSeconds(5);
    private bool _emergencyLatched;

    public ControllerStatus Status { get; private set; } = ControllerStatus.Stopped;
    public AutonomyMode Mode { get; private set; } = AutonomyMode.Manual;
    public string? LastReason { get; private set; }

    public ControllerResult Start(
        AutonomyMode mode,
        GameStateObservation observation,
        DateTimeOffset now,
        bool hasValidatedVision,
        bool hasInputBackend)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (_emergencyLatched)
            return Set(ControllerStatus.EmergencyStopped, "Аварийная остановка защёлкнута; перезапустите контроллер вручную.", now);
        if (Status == ControllerStatus.Running)
            return Set(Status, "Контроллер уже запущен.", now);

        Mode = mode;
        if (mode == AutonomyMode.Manual)
            return Set(ControllerStatus.Running, "Ручной режим: управление игрой остаётся у игрока.", now);

        var observationError = ValidateObservation(observation, now, requireUserConfirmation: mode == AutonomyMode.Assisted);
        if (observationError is not null)
            return Set(ControllerStatus.Blocked, observationError, now);

        if (mode == AutonomyMode.Autonomous && (!hasValidatedVision || !hasInputBackend))
            return Set(
                ControllerStatus.Blocked,
                "Автономный режим отключён: нет проверенного распознавания состояния и безопасного исполнительного модуля ввода.",
                now);

        if (mode == AutonomyMode.Autonomous)
            return Set(ControllerStatus.Blocked, "Для этой сборки автономное управление не реализовано.", now);

        return Set(ControllerStatus.Running,
            "Режим подсказок запущен. Бот предлагает следующий шаг, действие выполняет и подтверждает игрок.", now);
    }

    public ControllerResult Pause(DateTimeOffset now) =>
        Status == ControllerStatus.Running
            ? Set(ControllerStatus.Paused, "Работа приостановлена.", now)
            : Set(Status, "Пауза доступна только во время работы.", now);

    public ControllerResult Resume(GameStateObservation observation, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (Status != ControllerStatus.Paused)
            return Set(Status, "Контроллер не находится на паузе.", now);
        var error = ValidateObservation(observation, now, requireUserConfirmation: Mode == AutonomyMode.Assisted);
        return error is null
            ? Set(ControllerStatus.Running, "Работа возобновлена после проверки состояния.", now)
            : Set(ControllerStatus.Blocked, error, now);
    }

    public ControllerResult Stop(DateTimeOffset now)
    {
        _emergencyLatched = false;
        return Set(ControllerStatus.Stopped, "Контроллер остановлен.", now);
    }

    public ControllerResult EmergencyStop(DateTimeOffset now)
    {
        _emergencyLatched = true;
        return Set(ControllerStatus.EmergencyStopped, "Аварийная остановка: автоматические действия запрещены.", now);
    }

    private string? ValidateObservation(
        GameStateObservation observation,
        DateTimeOffset now,
        bool requireUserConfirmation)
    {
        if (!observation.GameIsForeground)
            return "Окно игры не в фокусе; продолжение запрещено.";
        if (observation.Phase != ObservedGamePhase.Investigation)
            return "Текущее состояние не подтверждено как расследование.";
        if (now - observation.ObservedAt < TimeSpan.Zero ||
            now - observation.ObservedAt > _maximumObservationAge)
            return "Наблюдение устарело; обновите состояние игры.";
        if (observation.Confidence < 0.9)
            return "Уверенность в состоянии ниже безопасного порога.";
        if (requireUserConfirmation && !observation.UserConfirmed)
            return "В режиме подсказок требуется подтверждение состояния игроком.";
        return null;
    }

    private ControllerResult Set(ControllerStatus status, string message, DateTimeOffset now)
    {
        Status = status;
        LastReason = message;
        return new ControllerResult(status, message, now);
    }
}

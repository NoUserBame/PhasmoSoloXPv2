namespace PhasmoSoloXP.Core.Rooms;

public enum RoomSignal
{
    TemperatureDrop,
    EmfReading,
    SpiritBoxResponse,
    UltravioletTrace,
    GhostWriting,
    DotsSighting,
    GhostInteraction,
    GhostEvent,
    Sound
}

public sealed record RoomObservation(
    string Room,
    RoomSignal Signal,
    DateTimeOffset ObservedAt,
    double Reliability = 1,
    string Note = "");

public sealed record RoomCandidate(
    string Room,
    double RelativeSupportPercent,
    double SupportScore,
    int IndependentSignals,
    bool MeetsHeuristicThreshold,
    string Explanation);

public sealed class RoomFinder(int minimumIndependentSignals = 3)
{
    public IReadOnlyList<RoomCandidate> Rank(IEnumerable<RoomObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(observations);
        if (minimumIndependentSignals < 2)
            throw new ArgumentOutOfRangeException(
                nameof(minimumIndependentSignals), "At least two independent signals are required.");

        var entries = observations.ToArray();
        if (entries.Any(entry => string.IsNullOrWhiteSpace(entry.Room)))
            throw new ArgumentException("Room names cannot be empty.", nameof(observations));
        if (entries.Any(entry => !double.IsFinite(entry.Reliability) ||
                                 entry.Reliability is < 0 or > 1))
            throw new ArgumentException("Reliability must be between 0 and 1.", nameof(observations));

        var roomScores = entries
            .GroupBy(entry => entry.Room.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var signals = group.GroupBy(entry => entry.Signal)
                    .Select(signalGroup => signalGroup.Max(entry => entry.Reliability))
                    .ToArray();
                return new
                {
                    Room = group.Key,
                    Score = signals.Sum(),
                    SignalCount = signals.Length
                };
            })
            .OrderByDescending(room => room.Score)
            .ThenByDescending(room => room.SignalCount)
            .ThenBy(room => room.Room, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var totalScore = roomScores.Sum(room => room.Score);
        return roomScores.Select(room => new RoomCandidate(
            room.Room,
            totalScore == 0 ? 0 : room.Score / totalScore * 100,
            room.Score,
            room.SignalCount,
            room.Score > 0 && room.SignalCount >= minimumIndependentSignals,
            room.Score > 0 && room.SignalCount >= minimumIndependentSignals
                ? "Несколько типов сигналов поддерживают комнату; подтверждение игроком всё ещё необходимо."
                : "Недостаточно независимых типов сигналов; комната остаётся кандидатом."))
            .ToArray();
    }

    public static string DisplayName(RoomSignal signal) => signal switch
    {
        RoomSignal.TemperatureDrop => "Падение температуры",
        RoomSignal.EmfReading => "Показание EMF",
        RoomSignal.SpiritBoxResponse => "Ответ Spirit Box",
        RoomSignal.UltravioletTrace => "Ультрафиолетовый след",
        RoomSignal.GhostWriting => "Письмо призрака",
        RoomSignal.DotsSighting => "Силуэт D.O.T.S.",
        RoomSignal.GhostInteraction => "Взаимодействие",
        RoomSignal.GhostEvent => "Событие призрака",
        RoomSignal.Sound => "Звук",
        _ => throw new ArgumentOutOfRangeException(nameof(signal))
    };
}

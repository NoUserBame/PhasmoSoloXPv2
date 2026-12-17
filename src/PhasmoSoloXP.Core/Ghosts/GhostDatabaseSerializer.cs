using System.Text.Json;
using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Game;

namespace PhasmoSoloXP.Core.Ghosts;

public sealed record GhostProfileSnapshot(
    string Name,
    EvidenceType[] Evidence,
    EvidenceType? GuaranteedEvidence,
    EvidenceType[] FakeEvidence,
    string Behavior,
    string HuntThreshold,
    string HuntSpeed,
    string SpecialMechanic);

public sealed record GhostDatabaseSnapshot(
    string GameVersion,
    string VerifiedOn,
    int GhostCount,
    IReadOnlyList<GhostProfileSnapshot> Ghosts);

public static class GhostDatabaseSerializer
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Serialize() => JsonSerializer.Serialize(
        new GhostDatabaseSnapshot(
            GameVersionInfo.TargetVersion,
            GameVersionInfo.DataVerifiedOn,
            GhostDatabase.All.Count,
            GhostDatabase.All.Select(ghost => new GhostProfileSnapshot(
                ghost.Name,
                ghost.Evidence.Order().ToArray(),
                ghost.GuaranteedEvidence,
                ghost.SpecialEvidence.Order().ToArray(),
                ghost.Behavior,
                ghost.HuntThreshold,
                ghost.HuntSpeed,
                ghost.SpecialMechanic)).ToArray()),
        Options);

    public static GhostDatabaseSnapshot Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var snapshot = JsonSerializer.Deserialize<GhostDatabaseSnapshot>(json)
                       ?? throw new JsonException("Ghost database document was empty.");
        if (!StringComparer.Ordinal.Equals(snapshot.GameVersion, GameVersionInfo.TargetVersion))
            throw new JsonException(
                $"Database version {snapshot.GameVersion} does not match target {GameVersionInfo.TargetVersion}.");
        if (snapshot.Ghosts is null ||
            snapshot.GhostCount != snapshot.Ghosts.Count ||
            snapshot.GhostCount != GameVersionInfo.ExpectedGhostCount)
            throw new JsonException("Ghost count does not match the serialized profile list.");
        if (snapshot.Ghosts.Any(ghost =>
                ghost is null ||
                string.IsNullOrWhiteSpace(ghost.Name) ||
                ghost.Evidence is null ||
                ghost.Evidence.Length != 3 ||
                ghost.Evidence.Distinct().Count() != 3 ||
                ghost.Evidence.Any(evidence => !Enum.IsDefined(evidence))))
            throw new JsonException("Every profile must have a name and exactly three unique valid primary evidence types.");
        if (snapshot.Ghosts.Select(ghost => ghost.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            != snapshot.Ghosts.Count)
            throw new JsonException("Ghost profile names must be unique.");
        return snapshot;
    }
}

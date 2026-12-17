namespace PhasmoSoloXP.Core.XP;

public sealed record ContractRecord(
    DateTimeOffset CompletedAt,
    string Map,
    string Room,
    string IdentifiedGhost,
    bool Successful,
    int Experience,
    string Difficulty = "Unknown",
    double DurationMinutes = 0);

public sealed record ExperienceStatistics(
    int Contracts,
    int SuccessfulContracts,
    int TotalExperience,
    double SuccessRatePercent,
    double TrackedMinutes,
    int TrackedExperience,
    double ExperiencePerMinute);

public static class ExperienceTracker
{
    public static ExperienceStatistics Summarize(IEnumerable<ContractRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var contracts = records.ToArray();
        var successful = contracts.Count(record => record.Successful);
        var timedContracts = contracts
            .Where(record => double.IsFinite(record.DurationMinutes) && record.DurationMinutes > 0)
            .ToArray();
        var trackedMinutes = timedContracts.Sum(record => record.DurationMinutes);
        var trackedExperience = timedContracts.Sum(record => record.Experience);
        var totalExperience = contracts.Sum(record => record.Experience);
        return new ExperienceStatistics(
            contracts.Length,
            successful,
            totalExperience,
            contracts.Length == 0 ? 0 : successful * 100d / contracts.Length,
            trackedMinutes,
            trackedExperience,
            trackedMinutes == 0 ? 0 : trackedExperience / trackedMinutes);
    }
}

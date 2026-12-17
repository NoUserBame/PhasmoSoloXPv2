namespace PhasmoSoloXP.Core.XP;

public sealed record ContractRecord(
    DateTimeOffset CompletedAt,
    string Map,
    string Room,
    string IdentifiedGhost,
    bool Successful,
    int Experience);

public sealed record ExperienceStatistics(
    int Contracts,
    int SuccessfulContracts,
    int TotalExperience,
    double SuccessRatePercent);

public static class ExperienceTracker
{
    public static ExperienceStatistics Summarize(IEnumerable<ContractRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var contracts = records.ToArray();
        var successful = contracts.Count(record => record.Successful);
        return new ExperienceStatistics(
            contracts.Length,
            successful,
            contracts.Sum(record => record.Experience),
            contracts.Length == 0 ? 0 : successful * 100d / contracts.Length);
    }
}

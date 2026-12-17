namespace PhasmoSoloXP.Core.XP;

public sealed record ContractOffer(
    string Name,
    int ExpectedExperience,
    double EstimatedMinutes,
    double? EstimatedSuccessRate);

public sealed record ContractProjection(
    string Name,
    double ExpectedExperiencePerMinute,
    double EstimatedSuccessRate);

public static class XPOptimizer
{
    public static IReadOnlyList<ContractProjection> RankOffers(IEnumerable<ContractOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);
        var projections = offers.Select(offer =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(offer.Name);
            if (offer.ExpectedExperience < 0)
                throw new ArgumentOutOfRangeException(nameof(offers), "Expected experience cannot be negative.");
            if (!double.IsFinite(offer.EstimatedMinutes) || offer.EstimatedMinutes <= 0)
                throw new ArgumentOutOfRangeException(nameof(offers), "Estimated duration must be positive.");
            if (offer.EstimatedSuccessRate is not { } successRate ||
                !double.IsFinite(successRate) || successRate is < 0 or > 1)
                throw new ArgumentException(
                    "A user-supplied success estimate between 0 and 1 is required; unknown risk is not guessed.",
                    nameof(offers));

            return new ContractProjection(
                offer.Name,
                offer.ExpectedExperience * successRate / offer.EstimatedMinutes,
                successRate);
        });

        return projections
            .OrderByDescending(projection => projection.ExpectedExperiencePerMinute)
            .ThenBy(projection => projection.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static double? HistoricalSuccessRate(
        IEnumerable<ContractRecord> records,
        string difficulty,
        out int sampleSize)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentException.ThrowIfNullOrWhiteSpace(difficulty);
        var matching = records
            .Where(record => StringComparer.OrdinalIgnoreCase.Equals(record.Difficulty, difficulty))
            .ToArray();
        sampleSize = matching.Length;
        return matching.Length == 0
            ? null
            : matching.Count(record => record.Successful) / (double)matching.Length;
    }
}

using PhasmoSoloXP.Core.Ghosts;

namespace PhasmoSoloXP.Core.Evidence;

public sealed record EvidenceRecommendation(
    EvidenceType Evidence,
    int CandidatesWithEvidence,
    int CandidatesWithoutEvidence,
    double InformationGainBits,
    string Explanation);

public sealed class EvidenceAdvisor
{
    public EvidenceRecommendation? RecommendNext(
        IEnumerable<GhostCandidate> candidates,
        IEnumerable<EvidenceType> observedEvidence)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(observedEvidence);

        var remaining = candidates.Select(candidate => candidate.Ghost).DistinctBy(ghost => ghost.Name).ToArray();
        if (remaining.Length < 2)
            return null;

        var observed = observedEvidence.ToHashSet();
        return GhostDatabase.EvidenceTypes
            .Where(evidence => !observed.Contains(evidence))
            .Select(evidence =>
            {
                var with = remaining.Count(ghost =>
                    ghost.Evidence.Contains(evidence) || ghost.SpecialEvidence.Contains(evidence));
                var without = remaining.Length - with;
                var gain = Entropy(with, without, remaining.Length);
                return new EvidenceRecommendation(
                    evidence,
                    with,
                    without,
                    gain,
                    $"Эта проверка разделяет оставшихся кандидатов на группы {with} и {without}.");
            })
            .Where(recommendation => recommendation.InformationGainBits > 0)
            .OrderByDescending(recommendation => recommendation.InformationGainBits)
            .ThenBy(recommendation => recommendation.Evidence)
            .FirstOrDefault();
    }

    private static double Entropy(int first, int second, int total)
    {
        static double Part(int count, int totalCount)
        {
            if (count == 0)
                return 0;
            var probability = (double)count / totalCount;
            return -probability * Math.Log2(probability);
        }

        return Part(first, total) + Part(second, total);
    }
}

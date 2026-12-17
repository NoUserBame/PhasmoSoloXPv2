using PhasmoSoloXP.Core.Ghosts;

namespace PhasmoSoloXP.Core.Evidence;

public sealed record GhostCandidate(
    GhostProfile Ghost,
    double Probability,
    string Explanation);

public sealed class EvidenceEngine
{
    public IReadOnlyList<GhostCandidate> FindCandidates(
        IEnumerable<EvidenceType> observedEvidence,
        InvestigationDifficulty difficulty,
        int customEvidenceSlots = 3)
    {
        ArgumentNullException.ThrowIfNull(observedEvidence);
        var observed = observedEvidence.ToHashSet();
        var availableSlots = difficulty.EvidenceSlots(customEvidenceSlots);

        var matches = GhostDatabase.All.Where(ghost =>
        {
            var actualEvidenceFound = observed.Count(evidence => ghost.Evidence.Contains(evidence));
            if (actualEvidenceFound > availableSlots)
                return false;

            if (availableSlots is > 0 and < 3 &&
                ghost.GuaranteedEvidence is { } guaranteed &&
                actualEvidenceFound == availableSlots &&
                !observed.Contains(guaranteed))
                return false;

            return observed.All(evidence =>
                ghost.Evidence.Contains(evidence) || ghost.SpecialEvidence.Contains(evidence));
        }).ToArray();

        if (matches.Length == 0)
            return [];

        var probability = 100d / matches.Length;
        return matches
            .Select(ghost => new GhostCandidate(
                ghost,
                probability,
                observed.Count == 0
                    ? "Улики ещё не отмечены; равномерный приоритет."
                    : $"Все отмеченные улики совместимы; совпадений: {observed.Count}."))
            .ToArray();
    }
}

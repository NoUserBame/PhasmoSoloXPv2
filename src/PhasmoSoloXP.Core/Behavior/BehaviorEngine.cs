using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Ghosts;

namespace PhasmoSoloXP.Core.Behavior;

public sealed class BehaviorEngine
{
    public string Describe(GhostProfile ghost)
    {
        ArgumentNullException.ThrowIfNull(ghost);
        return ghost.Behavior;
    }

    public IReadOnlyList<string> DescribeEvidence(GhostProfile ghost)
    {
        ArgumentNullException.ThrowIfNull(ghost);
        var clues = ghost.Evidence.Select(evidence => evidence.DisplayName()).ToList();
        if (ghost.GuaranteedEvidence is { } guaranteed)
            clues.Add($"Гарантированная улика на ограниченном количестве улик: {guaranteed.DisplayName()}");
        if (ghost.SpecialEvidence.Count > 0)
            clues.Add("Фальшивая улика: " + string.Join(", ",
                ghost.SpecialEvidence.Select(evidence => evidence.DisplayName())));
        return clues;
    }
}

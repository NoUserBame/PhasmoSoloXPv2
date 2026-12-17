using PhasmoSoloXP.Core.Evidence;

namespace PhasmoSoloXP.Core.Ghosts;

public sealed record GhostProfile(
    string Name,
    IReadOnlySet<EvidenceType> Evidence,
    string Behavior,
    EvidenceType? GuaranteedEvidence = null,
    IReadOnlySet<EvidenceType>? FakeEvidence = null,
    string HuntThreshold = "50%",
    string HuntSpeed = "1.7 m/s",
    string SpecialMechanic = "")
{
    public IReadOnlySet<EvidenceType> SpecialEvidence =>
        FakeEvidence ?? (IReadOnlySet<EvidenceType>)new HashSet<EvidenceType>();
}

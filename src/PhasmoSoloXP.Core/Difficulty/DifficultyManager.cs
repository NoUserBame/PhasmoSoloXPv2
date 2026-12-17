using PhasmoSoloXP.Core.Evidence;

namespace PhasmoSoloXP.Core.Difficulty;

public sealed record DifficultyProfile(
    InvestigationDifficulty Difficulty,
    string DisplayName,
    int EvidenceSlots,
    bool EvidenceCountIsConfigurable,
    string Note);

public static class DifficultyManager
{
    public static IReadOnlyList<DifficultyProfile> Profiles { get; } =
        Enum.GetValues<InvestigationDifficulty>()
            .Select(difficulty => GetProfile(difficulty))
            .ToArray();

    public static DifficultyProfile GetProfile(
        InvestigationDifficulty difficulty,
        int customEvidenceSlots = 3)
    {
        var slots = difficulty.EvidenceSlots(customEvidenceSlots);
        return new DifficultyProfile(
            difficulty,
            difficulty.DisplayName(),
            slots,
            difficulty == InvestigationDifficulty.Custom,
            difficulty == InvestigationDifficulty.Custom
                ? "Число улик задано вручную; остальные параметры контракта не считываются."
                : "Отображается только число улик. Остальные параметры сложности не считываются.");
    }
}

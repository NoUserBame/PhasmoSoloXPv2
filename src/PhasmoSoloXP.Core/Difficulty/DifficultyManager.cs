using PhasmoSoloXP.Core.Evidence;

namespace PhasmoSoloXP.Core.Difficulty;

public sealed record DifficultyProfile(
    InvestigationDifficulty Difficulty,
    string DisplayName,
    int EvidenceSlots,
    bool EvidenceCountIsConfigurable,
    string Note,
    int? PreparationTimeMinutes,
    double? StartingSanityPercent,
    double? HuntSanityThresholdPercent,
    double? SanityDrainMultiplier,
    double? RewardMultiplier,
    bool ParametersVerified);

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
                ? "Число улик задаётся вручную. Другие Custom-параметры можно менять в игре, но это приложение их не считывает."
                : "Для версии 0.21.0.0 здесь подтверждено только число улик. Остальные параметры не подтверждены и оставлены неизвестными.",
            PreparationTimeMinutes: null,
            StartingSanityPercent: null,
            HuntSanityThresholdPercent: null,
            SanityDrainMultiplier: null,
            RewardMultiplier: null,
            ParametersVerified: false);
    }
}

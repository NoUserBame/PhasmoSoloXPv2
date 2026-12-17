namespace PhasmoSoloXP.Core.Evidence;

public enum EvidenceType
{
    EmfLevel5,
    Dots,
    Ultraviolet,
    FreezingTemperatures,
    GhostOrb,
    GhostWriting,
    SpiritBox
}

public enum InvestigationDifficulty
{
    Amateur,
    Intermediate,
    Professional,
    Nightmare,
    Insanity,
    Custom,
}

public static class InvestigationDifficultyExtensions
{
    public static int EvidenceSlots(this InvestigationDifficulty difficulty, int customSlots = 3)
    {
        return difficulty switch
        {
            InvestigationDifficulty.Amateur or
                InvestigationDifficulty.Intermediate or
                InvestigationDifficulty.Professional => 3,
            InvestigationDifficulty.Nightmare => 2,
            InvestigationDifficulty.Insanity => 1,
            InvestigationDifficulty.Custom when customSlots is >= 0 and <= 3 => customSlots,
            InvestigationDifficulty.Custom => throw new ArgumentOutOfRangeException(
                nameof(customSlots), "Custom evidence slots must be between 0 and 3."),
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
        };
    }

    public static string DisplayName(this InvestigationDifficulty difficulty) => difficulty switch
    {
        InvestigationDifficulty.Amateur => "Любитель",
        InvestigationDifficulty.Intermediate => "Средняя",
        InvestigationDifficulty.Professional => "Профессионал",
        InvestigationDifficulty.Nightmare => "Кошмар",
        InvestigationDifficulty.Insanity => "Безумие",
        InvestigationDifficulty.Custom => "Своя сложность",
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
    };

    public static string DisplayName(this EvidenceType evidence) => evidence switch
    {
        EvidenceType.EmfLevel5 => "EMF 5",
        EvidenceType.Dots => "D.O.T.S.",
        EvidenceType.Ultraviolet => "Ультрафиолет",
        EvidenceType.FreezingTemperatures => "Минусовая температура",
        EvidenceType.GhostOrb => "Призрачный огонёк",
        EvidenceType.GhostWriting => "Письмо призрака",
        EvidenceType.SpiritBox => "Spirit Box",
        _ => throw new ArgumentOutOfRangeException(nameof(evidence))
    };
}

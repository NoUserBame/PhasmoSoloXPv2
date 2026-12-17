using PhasmoSoloXP.Core.Evidence;

namespace PhasmoSoloXP.Core.Inventory;

public enum EquipmentType
{
    Thermometer,
    EmfReader,
    SpiritBox,
    UltravioletLight,
    WritingBook,
    DotsProjector,
    VideoCamera,
    SmudgeSticks,
    Lighter,
    Crucifix,
    Salt
}

public enum InvestigationGoal
{
    SearchForRoom,
    FindMissingEvidence,
    PrepareForHunt
}

public sealed record InventorySnapshot(
    int CarrySlots,
    IReadOnlySet<EquipmentType> Available,
    IReadOnlySet<EquipmentType> Carried,
    IReadOnlySet<EquipmentType> Deployed);

public sealed record InventoryPlan(
    IReadOnlyList<EquipmentType> FirstTrip,
    IReadOnlyList<EquipmentType> LaterTrips,
    IReadOnlyList<EquipmentType> Unavailable,
    int? EstimatedTrips,
    int FreeSlots,
    string Explanation);

public sealed class InventoryManager
{
    public const int MinimumCarrySlots = 1;
    public const int MaximumCarrySlots = 10;

    public InventoryPlan Plan(
        InventorySnapshot inventory,
        InvestigationGoal goal,
        IEnumerable<EvidenceType>? missingEvidence = null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(inventory.Available);
        ArgumentNullException.ThrowIfNull(inventory.Carried);
        ArgumentNullException.ThrowIfNull(inventory.Deployed);
        if (inventory.CarrySlots is < MinimumCarrySlots or > MaximumCarrySlots)
            throw new ArgumentOutOfRangeException(nameof(inventory),
                $"Carry slots must be between {MinimumCarrySlots} and {MaximumCarrySlots}.");
        if (inventory.Carried.Count > inventory.CarrySlots)
            throw new ArgumentException("Carried items cannot exceed the available slots.", nameof(inventory));

        var requested = goal switch
        {
            InvestigationGoal.SearchForRoom =>
                [EquipmentType.Thermometer, EquipmentType.EmfReader, EquipmentType.SpiritBox],
            InvestigationGoal.FindMissingEvidence => GetEvidenceEquipment(missingEvidence),
            InvestigationGoal.PrepareForHunt =>
                [EquipmentType.SmudgeSticks, EquipmentType.Lighter, EquipmentType.Crucifix],
            _ => throw new ArgumentOutOfRangeException(nameof(goal))
        };

        var outstanding = requested.Distinct()
            .Where(item => !inventory.Carried.Contains(item) && !inventory.Deployed.Contains(item))
            .ToArray();
        var available = outstanding.Where(inventory.Available.Contains).ToArray();
        var unavailable = outstanding.Where(item => !inventory.Available.Contains(item)).ToArray();
        var freeSlots = inventory.CarrySlots - inventory.Carried.Count;
        var firstTrip = available.Take(freeSlots).ToArray();
        var laterTrips = available.Skip(freeSlots).ToArray();
        int? trips = available.Length == 0
            ? 0
            : freeSlots == 0
                ? null
                : (int)Math.Ceiling((double)available.Length / freeSlots);

        return new InventoryPlan(
            firstTrip,
            laterTrips,
            unavailable,
            trips,
            freeSlots,
            freeSlots == 0 && available.Length > 0
                ? "Все переносимые слоты заняты; сначала освободите место. Подбор и установка выполняются игроком."
                : unavailable.Length > 0
                ? "Часть нужного оборудования недоступна; план не выполняет подбор или установку."
                : "План учитывает переносимые и уже установленные предметы; действия выполняет игрок.");
    }

    public InventoryPlan Plan(
        InventorySnapshot inventory,
        InvestigationGoal goal,
        IReadOnlyList<EvidenceType> missingEvidence,
        IReadOnlyList<EvidenceType> candidateEvidence,
        int availableEvidenceSlots)
    {
        ArgumentNullException.ThrowIfNull(missingEvidence);
        ArgumentNullException.ThrowIfNull(candidateEvidence);
        if (availableEvidenceSlots is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(availableEvidenceSlots),
                "Available evidence slots must be between 0 and 3.");

        var prioritizedEvidence = candidateEvidence
            .Distinct()
            .Concat(missingEvidence.Distinct())
            .Distinct()
            .Take(Math.Max(availableEvidenceSlots, 1))
            .ToArray();
        return Plan(inventory, goal, prioritizedEvidence);
    }

    private static EquipmentType[] GetEvidenceEquipment(IEnumerable<EvidenceType>? evidence)
    {
        if (evidence is null)
            return [];
        return evidence.Distinct().Select(type => type switch
        {
            EvidenceType.EmfLevel5 => EquipmentType.EmfReader,
            EvidenceType.Dots => EquipmentType.DotsProjector,
            EvidenceType.Ultraviolet => EquipmentType.UltravioletLight,
            EvidenceType.FreezingTemperatures => EquipmentType.Thermometer,
            EvidenceType.GhostOrb => EquipmentType.VideoCamera,
            EvidenceType.GhostWriting => EquipmentType.WritingBook,
            EvidenceType.SpiritBox => EquipmentType.SpiritBox,
            _ => throw new ArgumentOutOfRangeException(nameof(evidence))
        }).ToArray();
    }
}

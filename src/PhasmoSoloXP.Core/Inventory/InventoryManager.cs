using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Game;
using PhasmoSoloXP.Core.Ghosts;

namespace PhasmoSoloXP.Core.Inventory;

public enum EquipmentType
{
    DotsProjector,
    EmfReader,
    Flashlight,
    WritingBook,
    SpiritBox,
    Thermometer,
    UltravioletLight,
    VideoCamera,
    Incense,
    Crucifix,
    DowsingRods,
    Firelight,
    HeadGear,
    Igniter,
    MotionSensor,
    ParabolicMicrophone,
    PhotoCamera,
    Salt,
    SanityMedication,
    SoundRecorder,
    SoundSensor,
    Tripod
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
    string Explanation,
    IReadOnlyList<EquipmentType> AlreadyHave,
    IReadOnlyList<EquipmentPlanItem> PrioritizedItems);

public sealed record EquipmentPlanItem(
    EquipmentType Equipment,
    int Priority,
    string Reason,
    bool AlreadyHave);

public sealed record EquipmentProfile(
    EquipmentType Equipment,
    string DisplayName,
    bool IsStarterLoadout,
    int TierCount,
    string Role);

public static class EquipmentCatalog
{
    public const string SourceVersion = GameVersionInfo.TargetVersion;
    public const int PortableEquipmentCount = GameVersionInfo.ExpectedPortableEquipmentCount;
    public const int TiersPerItem = 3;

    public static IReadOnlyList<EquipmentProfile> All { get; } =
    [
        new(EquipmentType.DotsProjector, "D.O.T.S. Projector", true, 3, "Улика D.O.T.S."),
        new(EquipmentType.EmfReader, "EMF Reader", true, 3, "Улика EMF 5 и поиск взаимодействий"),
        new(EquipmentType.Flashlight, "Фонарик", true, 3, "Освещение"),
        new(EquipmentType.WritingBook, "Ghost Writing Book", true, 3, "Улика Ghost Writing"),
        new(EquipmentType.SpiritBox, "Spirit Box", true, 3, "Улика Spirit Box"),
        new(EquipmentType.Thermometer, "Thermometer", true, 3, "Улика Freezing Temperatures и поиск комнаты"),
        new(EquipmentType.UltravioletLight, "UV Light", true, 3, "Улика Ultraviolet"),
        new(EquipmentType.VideoCamera, "Video Camera", true, 3, "Ghost Orbs и наблюдение"),
        new(EquipmentType.Crucifix, "Crucifix", false, 3, "Защита от начала охоты"),
        new(EquipmentType.DowsingRods, "Dowsing Rods", false, 3, "Поиск кости"),
        new(EquipmentType.Firelight, "Firelight", false, 3, "Свет и поддержка рассудка"),
        new(EquipmentType.HeadGear, "Head Gear", false, 3, "Наблюдение или освещение без рук"),
        new(EquipmentType.Igniter, "Igniter", false, 3, "Источник огня"),
        new(EquipmentType.Incense, "Incense", false, 3, "Защита и дезориентация призрака"),
        new(EquipmentType.MotionSensor, "Motion Sensor", false, 3, "Отслеживание движения"),
        new(EquipmentType.ParabolicMicrophone, "Parabolic Microphone", false, 3, "Поиск звуков и особенностей"),
        new(EquipmentType.PhotoCamera, "Photo Camera", false, 3, "Фотографии и награды"),
        new(EquipmentType.Salt, "Salt", false, 3, "Следы и взаимодействие"),
        new(EquipmentType.SanityMedication, "Sanity Medication", false, 3, "Восстановление рассудка"),
        new(EquipmentType.SoundRecorder, "Sound Recorder", false, 3, "Запись звуков"),
        new(EquipmentType.SoundSensor, "Sound Sensor", false, 3, "Отслеживание звуков"),
        new(EquipmentType.Tripod, "Tripod", false, 3, "Установка видеокамеры")
    ];
}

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
                [EquipmentType.Incense, EquipmentType.Igniter, EquipmentType.Crucifix],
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
                : "План учитывает переносимые и уже установленные предметы; действия выполняет игрок.",
            requested.Where(item => inventory.Carried.Contains(item) || inventory.Deployed.Contains(item))
                .Distinct().ToArray(),
            requested.Distinct().Select((equipment, index) =>
                new EquipmentPlanItem(
                    equipment,
                    index + 1,
                    inventory.Carried.Contains(equipment) ? "Уже при себе." :
                    inventory.Deployed.Contains(equipment) ? "Уже установлено." :
                    inventory.Available.Contains(equipment) ? "Нужно по выбранной цели." : "Недоступно в текущем инвентаре.",
                    inventory.Carried.Contains(equipment) || inventory.Deployed.Contains(equipment)))
                .ToArray());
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

        if (availableEvidenceSlots == 0 && goal == InvestigationGoal.FindMissingEvidence)
            return Plan(inventory, goal, []);

        var prioritizedEvidence = candidateEvidence
            .Distinct()
            .Concat(missingEvidence.Distinct())
            .Distinct()
            .Take(availableEvidenceSlots)
            .ToArray();
        return Plan(inventory, goal, prioritizedEvidence);
    }

    public InventoryPlan PlanForCandidates(
        InventorySnapshot inventory,
        InvestigationGoal goal,
        IReadOnlyList<EvidenceType> observedEvidence,
        IReadOnlyList<GhostProfile> candidates,
        int availableEvidenceSlots)
    {
        ArgumentNullException.ThrowIfNull(observedEvidence);
        ArgumentNullException.ThrowIfNull(candidates);
        if (availableEvidenceSlots is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(availableEvidenceSlots));

        if (goal != InvestigationGoal.FindMissingEvidence)
            return Plan(inventory, goal, observedEvidence);
        if (availableEvidenceSlots == 0)
            return Plan(inventory, goal, []);
        if (candidates.Count == 0)
        {
            var emptyPlan = Plan(inventory, goal, []);
            return emptyPlan with
            {
                Explanation = "Совместимых кандидатов нет; проверьте противоречивые улики перед выбором оборудования.",
                PrioritizedItems = []
            };
        }

        var observed = observedEvidence.ToHashSet();
        var remainingEvidence = Enum.GetValues<EvidenceType>()
            .Where(evidence => !observed.Contains(evidence))
            .Select(evidence => new
            {
                Evidence = evidence,
                Gain = InformationGain(candidates, evidence)
            })
            .OrderByDescending(item => item.Gain)
            .ThenBy(item => item.Evidence)
            .Take(availableEvidenceSlots)
            .Select(item => item.Evidence)
            .ToArray();

        return Plan(inventory, goal, remainingEvidence);
    }

    private static double InformationGain(IReadOnlyList<GhostProfile> candidates, EvidenceType evidence)
    {
        if (candidates.Count == 0)
            return 0;
        var withEvidence = candidates.Count(ghost =>
            ghost.Evidence.Contains(evidence) || ghost.SpecialEvidence.Contains(evidence));
        var withoutEvidence = candidates.Count - withEvidence;
        static double Entropy(int count, int total)
        {
            if (count == 0)
                return 0;
            var probability = (double)count / total;
            return -probability * Math.Log2(probability);
        }

        return Entropy(withEvidence, candidates.Count) + Entropy(withoutEvidence, candidates.Count);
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

using PhasmoSoloXP.Core.Autonomy;
using PhasmoSoloXP.Core.Difficulty;
using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Game;
using PhasmoSoloXP.Core.Ghosts;
using PhasmoSoloXP.Core.Inventory;
using PhasmoSoloXP.Core.Rooms;
using PhasmoSoloXP.Core.XP;

var checks = new (string Name, Action Run)[]
{
    ("0.21 reference roster contains 30 ghost profiles", TestDatabase),
    ("Mimic fake orbs do not count as real evidence", TestMimic),
    ("impossible clue combination returns no candidates", TestImpossibleEvidence),
    ("limited evidence still retains compatible candidates", TestLimitedEvidence),
    ("all evidence subsets retain the source ghost at each available slot count", TestEvidenceCombinations),
    ("difficulty evidence counts are explicit", TestDifficultyProfiles),
    ("version marker warns about known newer game release", TestVersionInfo),
    ("ghost database JSON round-trips with version and count validation", TestGhostSerialization),
    ("map and equipment inventories match the versioned reference", TestMapAndEquipmentCatalog),
    ("evidence advisor recommends a discriminating check", TestEvidenceAdvisor),
    ("process manager handles absent game safely", TestProcessManager),
    ("shared dark ComboBox template is present", TestComboBoxStyle),
    ("room signals require independent support", TestRoomFinder),
    ("map routes use only observed passages", TestMapManager),
    ("inventory plans respect capacity and deployed items", TestInventoryPlanner),
    ("controller blocks unverified and autonomous modes", TestAutonomySafety),
    ("XP optimizer requires explicit risk estimates", TestXpOptimizer),
    ("assisted planner recommends a useful next step", TestInvestigationPlanner),
    ("experience statistics handle empty history and success rate", TestExperience)
};

var failures = new List<string>();
foreach (var (name, run) in checks)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failures.Add($"FAIL {name}: {exception.Message}");
    }
}

foreach (var failure in failures)
    Console.Error.WriteLine(failure);

return failures.Count == 0 ? 0 : 1;

static void TestDatabase()
{
    Equal("0.21.0.0", GhostDatabase.SourceVersion);
    Equal(GameVersionInfo.ExpectedGhostCount, GhostDatabase.All.Count);
    Equal(GhostDatabase.All.Count, GhostDatabase.All.Select(ghost => ghost.Name).Distinct().Count());
    True(GhostDatabase.All.All(ghost => ghost.Evidence.Count == 3));
    True(GhostDatabase.All.All(ghost => !string.IsNullOrWhiteSpace(ghost.Behavior)));
    True(GhostDatabase.All.All(ghost => !string.IsNullOrWhiteSpace(ghost.HuntThreshold)));
    True(GhostDatabase.All.Any(ghost => ghost.Name == "Aswang"));
    True(GhostDatabase.All.Any(ghost => ghost.Name == "Deildegast"));
    True(GhostDatabase.All.Any(ghost => ghost.Name == "Kormos"));
}

static void TestMimic()
{
    var engine = new EvidenceEngine();
    var clues = new[]
    {
        EvidenceType.GhostOrb,
        EvidenceType.Ultraviolet,
        EvidenceType.FreezingTemperatures,
        EvidenceType.SpiritBox
    };
    var candidates = engine.FindCandidates(clues, InvestigationDifficulty.Professional);
    Equal(1, candidates.Count);
    Equal("The Mimic", candidates[0].Ghost.Name);

    var realCluesOnly = engine.FindCandidates(
        [EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox],
        InvestigationDifficulty.Professional);
    True(realCluesOnly.Any(candidate => candidate.Ghost.Name == "The Mimic"));
}

static void TestImpossibleEvidence()
{
    var candidates = new EvidenceEngine().FindCandidates(
        [EvidenceType.Dots, EvidenceType.SpiritBox, EvidenceType.FreezingTemperatures],
        InvestigationDifficulty.Professional);
    True(candidates.Count == 0);
}

static void TestLimitedEvidence()
{
    var engine = new EvidenceEngine();
    Equal(GameVersionInfo.ExpectedGhostCount,
        engine.FindCandidates([], InvestigationDifficulty.Custom, 0).Count);

    var nightmare = engine.FindCandidates(
        [EvidenceType.Dots, EvidenceType.GhostOrb],
        InvestigationDifficulty.Nightmare);
    True(nightmare.Any(candidate => candidate.Ghost.Name == "Banshee"));

    var insanity = engine.FindCandidates(
        [EvidenceType.Dots, EvidenceType.GhostOrb],
        InvestigationDifficulty.Insanity);
    True(insanity.Count == 0);

    var goryoWithoutGuaranteed = engine.FindCandidates(
        [EvidenceType.EmfLevel5, EvidenceType.Ultraviolet],
        InvestigationDifficulty.Nightmare);
    True(goryoWithoutGuaranteed.All(candidate => candidate.Ghost.Name != "Goryo"));
    var goryoWithGuaranteed = engine.FindCandidates(
        [EvidenceType.Dots, EvidenceType.EmfLevel5],
        InvestigationDifficulty.Nightmare);
    True(goryoWithGuaranteed.Any(candidate => candidate.Ghost.Name == "Goryo"));
}

static void TestEvidenceCombinations()
{
    var engine = new EvidenceEngine();
    var types = GhostDatabase.EvidenceTypes.ToArray();
    var combinations = Enumerable.Range(1, 3)
        .SelectMany(size => Choose(types, size))
        .ToArray();

    foreach (var combination in combinations)
    {
        var standard = engine.FindCandidates(combination, InvestigationDifficulty.Professional);
        True(standard.All(candidate => combination.All(evidence =>
            candidate.Ghost.Evidence.Contains(evidence) || candidate.Ghost.SpecialEvidence.Contains(evidence))));
        var expectedNames = GhostDatabase.All.Where(ghost =>
                combination.Count(evidence => ghost.Evidence.Contains(evidence)) <= 3 &&
                combination.All(evidence =>
                    ghost.Evidence.Contains(evidence) || ghost.SpecialEvidence.Contains(evidence)))
            .Select(ghost => ghost.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var actualNames = standard.Select(candidate => candidate.Ghost.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        True(expectedNames.SequenceEqual(actualNames, StringComparer.Ordinal));

        foreach (var difficulty in Enum.GetValues<InvestigationDifficulty>())
        {
            var slots = difficulty == InvestigationDifficulty.Custom ? 3 : difficulty.EvidenceSlots();
            if (combination.Length > slots)
                continue;
            var candidates = engine.FindCandidates(combination, difficulty, slots);
            var expectedForDifficulty = GhostDatabase.All.Where(ghost =>
                    combination.Count(evidence => ghost.Evidence.Contains(evidence)) <= slots &&
                    (slots == 3 ||
                     ghost.GuaranteedEvidence is not { } guaranteed ||
                     combination.Count(evidence => ghost.Evidence.Contains(evidence)) < slots ||
                     combination.Contains(guaranteed)) &&
                    combination.All(evidence =>
                        ghost.Evidence.Contains(evidence) || ghost.SpecialEvidence.Contains(evidence)))
                .Select(ghost => ghost.Name)
                .Order(StringComparer.Ordinal)
                .ToArray();
            True(expectedForDifficulty.SequenceEqual(
                candidates.Select(candidate => candidate.Ghost.Name).Order(StringComparer.Ordinal),
                StringComparer.Ordinal));
        }
    }

    var fourClueMimic = engine.FindCandidates(
        [EvidenceType.SpiritBox, EvidenceType.Ultraviolet,
            EvidenceType.FreezingTemperatures, EvidenceType.GhostOrb],
        InvestigationDifficulty.Professional);
    Equal(1, fourClueMimic.Count);
    Equal("The Mimic", fourClueMimic[0].Ghost.Name);
}

static IEnumerable<EvidenceType[]> Choose(EvidenceType[] input, int count, int start = 0)
{
    if (count == 0)
    {
        yield return [];
        yield break;
    }

    for (var index = start; index <= input.Length - count; index++)
    {
        foreach (var tail in Choose(input, count - 1, index + 1))
            yield return [input[index], .. tail];
    }
}

static void TestExperience()
{
    var empty = ExperienceTracker.Summarize([]);
    Equal(0, empty.Contracts);
    Equal(0d, empty.SuccessRatePercent);

    var records = new[]
    {
        new ContractRecord(DateTimeOffset.UtcNow, "Map", "Room", "Spirit", true, 120, "Professional", 1),
        new ContractRecord(DateTimeOffset.UtcNow, "Map", "Room", "Spirit", false, 50, "Professional", 2),
        new ContractRecord(DateTimeOffset.UtcNow, "Map", "Room", "Spirit", false, 500, "Professional")
    };
    var statistics = ExperienceTracker.Summarize(records);
    Equal(3, statistics.Contracts);
    Equal(1, statistics.SuccessfulContracts);
    Equal(670, statistics.TotalExperience);
    Near(100d / 3, statistics.SuccessRatePercent);
    Equal(3d, statistics.TrackedMinutes);
    Equal(170, statistics.TrackedExperience);
    Near(170d / 3, statistics.ExperiencePerMinute);
}

static void TestDifficultyProfiles()
{
    Equal(3, DifficultyManager.GetProfile(InvestigationDifficulty.Amateur).EvidenceSlots);
    Equal(3, DifficultyManager.GetProfile(InvestigationDifficulty.Intermediate).EvidenceSlots);
    Equal(3, DifficultyManager.GetProfile(InvestigationDifficulty.Professional).EvidenceSlots);
    Equal(2, DifficultyManager.GetProfile(InvestigationDifficulty.Nightmare).EvidenceSlots);
    Equal(1, DifficultyManager.GetProfile(InvestigationDifficulty.Insanity).EvidenceSlots);
    Equal(0, DifficultyManager.GetProfile(InvestigationDifficulty.Custom, 0).EvidenceSlots);
    True(DifficultyManager.Profiles.All(profile => !profile.ParametersVerified));
    True(DifficultyManager.Profiles.All(profile => profile.PreparationTimeMinutes is null));
    True(DifficultyManager.Profiles.All(profile => profile.RewardMultiplier is null));
    Throws<ArgumentOutOfRangeException>(() =>
        DifficultyManager.GetProfile(InvestigationDifficulty.Custom, 4));
}

static void TestVersionInfo()
{
    Equal("0.21.0.0", GameVersionInfo.TargetVersion);
    Equal(4, GameVersionInfo.Sources.Count);
    Equal(GameDataFreshness.Current,
        GameVersionInfo.CheckFreshness("0.21.0.0").Freshness);
    Equal(GameDataFreshness.VersionMismatch,
        GameVersionInfo.CheckFreshness("0.21.1.0").Freshness);
    Equal(GameDataFreshness.Unknown,
        GameVersionInfo.CheckFreshness(null).Freshness);
    True(GameVersionInfo.CheckFreshness(null).Message.Contains("0.21.1.0", StringComparison.Ordinal));
}

static void TestGhostSerialization()
{
    var json = GhostDatabaseSerializer.Serialize();
    var snapshot = GhostDatabaseSerializer.Deserialize(json);
    Equal(GameVersionInfo.TargetVersion, snapshot.GameVersion);
    Equal(GameVersionInfo.ExpectedGhostCount, snapshot.GhostCount);
    Equal(GameVersionInfo.ExpectedGhostCount, snapshot.Ghosts.Count);
    True(snapshot.Ghosts.Single(ghost => ghost.Name == "The Mimic")
        .FakeEvidence.Contains(EvidenceType.GhostOrb));
    Throws<System.Text.Json.JsonException>(() =>
        GhostDatabaseSerializer.Deserialize(json.Replace("0.21.0.0", "0.20.0.0", StringComparison.Ordinal)));
    Throws<System.Text.Json.JsonException>(() =>
        GhostDatabaseSerializer.Deserialize(json.Replace("\"GhostCount\": 30", "\"GhostCount\": 29", StringComparison.Ordinal)));
}

static void TestMapAndEquipmentCatalog()
{
    Equal(GameVersionInfo.ExpectedBaseMapCount + GameVersionInfo.ExpectedRestrictedMapVariantCount,
        MapDatabase.Maps.Count);
    Equal(GameVersionInfo.ExpectedBaseMapCount,
        MapDatabase.Profiles.Count(map => !map.IsRestrictedVariant));
    Equal(GameVersionInfo.ExpectedRestrictedMapVariantCount,
        MapDatabase.Profiles.Count(map => map.IsRestrictedVariant));
    True(MapDatabase.Maps.Contains("Nell's Diner"));
    True(MapDatabase.Maps.Contains("42 Edgefield Road"));
    Equal(17, RoomDatabase.Entries.Count);
    True(RoomDatabase.Find("42 Edgefield Road")?.HasVerifiedRoomPlan == false);
    Equal(GameVersionInfo.ExpectedPortableEquipmentCount, EquipmentCatalog.All.Count);
    Equal(GameVersionInfo.ExpectedPortableEquipmentCount, Enum.GetValues<EquipmentType>().Length);
    True(EquipmentCatalog.All.All(profile => profile.TierCount == 3));
    True(EquipmentCatalog.All.Any(profile => profile.Equipment == EquipmentType.DowsingRods));
    True(EquipmentCatalog.All.Any(profile => profile.Equipment == EquipmentType.SoundRecorder));
}

static void TestEvidenceAdvisor()
{
    var candidates = new[]
    {
        new GhostCandidate(GhostDatabase.All.Single(ghost => ghost.Name == "Banshee"), 50, ""),
        new GhostCandidate(GhostDatabase.All.Single(ghost => ghost.Name == "Demon"), 50, "")
    };
    var recommendation = new EvidenceAdvisor().RecommendNext(candidates, []);
    True(recommendation is not null);
    True(recommendation!.InformationGainBits > 0);
    Equal(1, recommendation.CandidatesWithEvidence);
    Equal(1, recommendation.CandidatesWithoutEvidence);
}

static void TestProcessManager()
{
    var manager = new GameProcessManager();
    var processes = manager.FindProcesses();
    True(processes is not null);
    var impossible = new GameProcessOption(999999999, "Phasmophobia.exe", "test", true);
    var status = manager.Connect(impossible);
    Equal(GameConnectionState.Lost, status.State);

    var connected = new GameConnectionStatus(
        GameConnectionState.Connected, "Phasmophobia.exe", 999999999, "Test", "Test");
    var checkedStatus = manager.Check(connected);
    Equal(GameConnectionState.Lost, checkedStatus.State);
}

static void TestComboBoxStyle()
{
    var resourcePath = "src/PhasmoSoloXP.App/App.xaml";
    True(File.Exists(resourcePath));
    var resources = File.ReadAllText(resourcePath);
    True(resources.Contains("Style TargetType=\"ComboBox\"", StringComparison.Ordinal));
    True(resources.Contains("ComboBoxItem", StringComparison.Ordinal));
    True(resources.Contains("IsMouseOver", StringComparison.Ordinal));
    True(resources.Contains("#171D2B", StringComparison.Ordinal));
    True(resources.Contains("ComboBoxToggleButton", StringComparison.Ordinal));
}

static void TestRoomFinder()
{
    var now = DateTimeOffset.UtcNow;
    var finder = new RoomFinder(minimumIndependentSignals: 3);
    var repeatedSignal = finder.Rank([
        new RoomObservation("Kitchen", RoomSignal.GhostInteraction, now),
        new RoomObservation("Kitchen", RoomSignal.GhostInteraction, now.AddSeconds(1))
    ]);
    Equal(1, repeatedSignal.Single().IndependentSignals);
    True(!repeatedSignal.Single().MeetsHeuristicThreshold);

    var corroborated = finder.Rank([
        new RoomObservation("Kitchen", RoomSignal.TemperatureDrop, now),
        new RoomObservation("Kitchen", RoomSignal.EmfReading, now.AddSeconds(1)),
        new RoomObservation("Kitchen", RoomSignal.GhostEvent, now.AddSeconds(2))
    ]);
    True(corroborated.Single().MeetsHeuristicThreshold);
    var zeroWeight = finder.Rank([
        new RoomObservation("Hall", RoomSignal.TemperatureDrop, now, 0),
        new RoomObservation("Hall", RoomSignal.EmfReading, now, 0),
        new RoomObservation("Hall", RoomSignal.GhostEvent, now, 0)
    ]);
    True(!zeroWeight.Single().MeetsHeuristicThreshold);
}

static void TestMapManager()
{
    var manager = new MapManager();
    True(manager.FindKnownRoute("Map", "A", "B") is null);
    manager.RecordPassage("Map", "A", "Hall");
    manager.RecordPassage("Map", "Hall", "B");
    var route = manager.FindKnownRoute("Map", "A", "B");
    True(route is not null);
    Equal("A,Hall,B", string.Join(',', route!));
}

static void TestInventoryPlanner()
{
    var planner = new InventoryManager();
    var snapshot = new InventorySnapshot(
        1,
        Enum.GetValues<EquipmentType>().ToHashSet(),
        new HashSet<EquipmentType>(),
        new HashSet<EquipmentType> { EquipmentType.EmfReader });
    var plan = planner.Plan(snapshot, InvestigationGoal.FindMissingEvidence,
        [EvidenceType.EmfLevel5, EvidenceType.Ultraviolet, EvidenceType.GhostOrb]);
    Equal<int?>(2, plan.EstimatedTrips);
    Equal(1, plan.FirstTrip.Count);
    Equal(1, plan.LaterTrips.Count);
    True(!plan.FirstTrip.Contains(EquipmentType.EmfReader));

    var fullHands = planner.Plan(
        new InventorySnapshot(1,
            Enum.GetValues<EquipmentType>().ToHashSet(),
            new HashSet<EquipmentType> { EquipmentType.Salt },
            new HashSet<EquipmentType>()),
        InvestigationGoal.PrepareForHunt);
    Equal(0, fullHands.FreeSlots);
    True(fullHands.EstimatedTrips is null);

    var missing = planner.Plan(
        new InventorySnapshot(2, new HashSet<EquipmentType>(), new HashSet<EquipmentType>(), new HashSet<EquipmentType>()),
        InvestigationGoal.PrepareForHunt);
    Equal(3, missing.Unavailable.Count);

    var noCandidates = planner.PlanForCandidates(
        snapshot, InvestigationGoal.FindMissingEvidence, [],
        Array.Empty<GhostProfile>(), 3);
    Equal(0, noCandidates.PrioritizedItems.Count);
    True(noCandidates.Explanation.Contains("кандидатов нет", StringComparison.Ordinal));
}

static void TestAutonomySafety()
{
    var controller = new AutonomousController();
    var now = DateTimeOffset.UtcNow;
    var unconfirmed = new GameStateObservation(
        ObservedGamePhase.Investigation, 1, true, false, now);
    Equal(ControllerStatus.Blocked,
        controller.Start(AutonomyMode.Assisted, unconfirmed, now, false, false).Status);

    var confirmed = unconfirmed with { UserConfirmed = true };
    Equal(ControllerStatus.Running,
        controller.Start(AutonomyMode.Assisted, confirmed, now, false, false).Status);
    Equal(ControllerStatus.Paused, controller.Pause(now).Status);
    Equal(ControllerStatus.Blocked,
        controller.Resume(confirmed with { GameIsForeground = false }, now).Status);

    var staleController = new AutonomousController();
    Equal(ControllerStatus.Blocked,
        staleController.Start(AutonomyMode.Assisted, confirmed with { ObservedAt = now.AddSeconds(-10) }, now,
            false, false).Status);

    var freshController = new AutonomousController();
    var autonomous = freshController.Start(AutonomyMode.Autonomous, confirmed, now, false, false);
    Equal(ControllerStatus.Blocked, autonomous.Status);
    True(autonomous.Message.Contains("Автономный режим отключён", StringComparison.Ordinal));

    Equal(ControllerStatus.EmergencyStopped, freshController.EmergencyStop(now).Status);
    Equal(ControllerStatus.EmergencyStopped,
        freshController.Start(AutonomyMode.Manual, confirmed, now, false, false).Status);
    Equal(ControllerStatus.Stopped, freshController.Stop(now).Status);
}

static void TestXpOptimizer()
{
    var ranked = XPOptimizer.RankOffers([
        new ContractOffer("Safe", 100, 10, 0.9),
        new ContractOffer("Fast", 70, 5, 0.7)
    ]);
    Equal("Fast", ranked[0].Name);
    Near(9.8, ranked[0].ExpectedExperiencePerMinute);

    Throws<ArgumentException>(() => XPOptimizer.RankOffers([
        new ContractOffer("Unknown risk", 100, 10, null)
    ]));

    var history = new[]
    {
        new ContractRecord(DateTimeOffset.UtcNow, "A", "B", "Spirit", true, 50, "Professional"),
        new ContractRecord(DateTimeOffset.UtcNow, "A", "B", "Spirit", false, 10, "Professional")
    };
    var rate = XPOptimizer.HistoricalSuccessRate(history, "Professional", out var samples);
    Equal(2, samples);
    Equal(0.5, rate!.Value);
    True(XPOptimizer.HistoricalSuccessRate(history, "Insanity", out samples) is null);
    Equal(0, samples);
}

static void TestInvestigationPlanner()
{
    var candidates = new[]
    {
        new GhostCandidate(GhostDatabase.All.Single(ghost => ghost.Name == "Banshee"), 50, ""),
        new GhostCandidate(GhostDatabase.All.Single(ghost => ghost.Name == "Demon"), 50, "")
    };
    var planner = new InvestigationPlanner();
    var outsideInvestigation = planner.SuggestNext(
        ObservedGamePhase.MainMenu, candidates, [], []);
    True(outsideInvestigation.Title.Contains("Подтвердите", StringComparison.Ordinal));

    var step = planner.SuggestNext(
        ObservedGamePhase.Investigation, candidates, [], [new RoomCandidate("Kitchen", 100, 3, 3, true, "")]);
    True(step.Title.Contains("Проверьте улику", StringComparison.Ordinal));
}

static void True(bool condition)
{
    if (!condition)
        throw new InvalidOperationException("Assertion was false.");
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}

static void Near(double expected, double actual)
{
    if (Math.Abs(expected - actual) > 0.0001)
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}

static void Throws<TException>(Action action) where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        return;
    }
    throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
}

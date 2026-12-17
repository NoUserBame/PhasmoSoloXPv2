using PhasmoSoloXP.Core.Evidence;
using PhasmoSoloXP.Core.Ghosts;
using PhasmoSoloXP.Core.XP;

var checks = new (string Name, Action Run)[]
{
    ("reference database contains 27 unique ghosts with three real clues", TestDatabase),
    ("Mimic fake orbs do not count as real evidence", TestMimic),
    ("impossible clue combination returns no candidates", TestImpossibleEvidence),
    ("limited evidence still retains compatible candidates", TestLimitedEvidence),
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
    Equal(27, GhostDatabase.All.Count);
    Equal(GhostDatabase.All.Count, GhostDatabase.All.Select(ghost => ghost.Name).Distinct().Count());
    True(GhostDatabase.All.All(ghost => ghost.Evidence.Count == 3));
    True(GhostDatabase.All.All(ghost => !string.IsNullOrWhiteSpace(ghost.Behavior)));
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
    var candidates = engine.FindCandidates(clues, InvestigationDifficulty.Standard);
    Equal(1, candidates.Count);
    Equal("The Mimic", candidates[0].Ghost.Name);

    var realCluesOnly = engine.FindCandidates(
        [EvidenceType.Ultraviolet, EvidenceType.FreezingTemperatures, EvidenceType.SpiritBox],
        InvestigationDifficulty.Standard);
    True(realCluesOnly.Any(candidate => candidate.Ghost.Name == "The Mimic"));
}

static void TestImpossibleEvidence()
{
    var candidates = new EvidenceEngine().FindCandidates(
        [EvidenceType.Dots, EvidenceType.SpiritBox, EvidenceType.FreezingTemperatures],
        InvestigationDifficulty.Standard);
    True(candidates.Count == 0);
}

static void TestLimitedEvidence()
{
    var engine = new EvidenceEngine();
    var nightmare = engine.FindCandidates(
        [EvidenceType.Dots, EvidenceType.GhostOrb],
        InvestigationDifficulty.Nightmare);
    True(nightmare.Any(candidate => candidate.Ghost.Name == "Banshee"));

    var insanity = engine.FindCandidates(
        [EvidenceType.Dots, EvidenceType.GhostOrb],
        InvestigationDifficulty.Insanity);
    True(insanity.Count == 0);
}

static void TestExperience()
{
    var empty = ExperienceTracker.Summarize([]);
    Equal(0, empty.Contracts);
    Equal(0d, empty.SuccessRatePercent);

    var records = new[]
    {
        new ContractRecord(DateTimeOffset.UtcNow, "Map", "Room", "Spirit", true, 120),
        new ContractRecord(DateTimeOffset.UtcNow, "Map", "Room", "Spirit", false, 50)
    };
    var statistics = ExperienceTracker.Summarize(records);
    Equal(2, statistics.Contracts);
    Equal(1, statistics.SuccessfulContracts);
    Equal(170, statistics.TotalExperience);
    Equal(50d, statistics.SuccessRatePercent);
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

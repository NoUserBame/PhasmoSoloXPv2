namespace PhasmoSoloXP.Core.Game;

public sealed record GameDataSource(string Name, string Url, string Authority, string CheckedOn);

public enum GameDataFreshness
{
    Current,
    VersionMismatch,
    Unknown
}

public sealed record GameDataFreshnessStatus(
    GameDataFreshness Freshness,
    string Message);

public static class GameVersionInfo
{
    public const string TargetVersion = "0.21.0.0";
    public const string LatestKnownVersion = "0.21.1.0";
    public const string LatestKnownVersionReleaseDate = "2026-12-17";
    public const string DataVerifiedOn = "2026-12-17";
    public const int ExpectedGhostCount = 30;
    public const int ExpectedBaseMapCount = 13;
    public const int ExpectedRestrictedMapVariantCount = 4;
    public const int ExpectedPortableEquipmentCount = 22;

    public static IReadOnlyList<GameDataSource> Sources { get; } =
    [
        new(
            "Kinetic Games / Steam - v0.21.0.0 December Update Patch Notes",
            "https://store.steampowered.com/news/app/739630/view/1851095567591013",
            "Official developer announcement",
            DataVerifiedOn),
        new(
            "Kinetic Games / Steam - v0.21.1.0 Patch Notes",
            "https://store.steampowered.com/news/app/739630/view/1852363463733619",
            "Official developer announcement",
            DataVerifiedOn),
        new(
            "Phasmophobia reference dataset (ghosts, maps, equipment), commit 490db4d",
            "https://github.com/slizzedxtr/dxtrslizze/tree/490db4d55e124132478fd0d24faf57e7ed9ed4d0/phasmophobia",
            "Community reference; cross-check against the official patch notes and linked wiki sources",
            DataVerifiedOn),
        new(
            "Phasmophobia version tracker, commit c886d4e",
            "https://github.com/greemeister/greemeister.github.io/blob/c886d4e943bef46732192a7bc074a9995613f005/EvidenceTracker/js/version.mjs",
            "Community version tracker; cites Steam update announcement",
            DataVerifiedOn)
    ];

    public static GameDataFreshnessStatus CheckFreshness(string? detectedVersion)
    {
        if (string.IsNullOrWhiteSpace(detectedVersion))
            return new(
                GameDataFreshness.Unknown,
                $"Версия базы {TargetVersion}; версию игры автоматически проверить не удалось. " +
                $"Известен более новый выпуск {LatestKnownVersion} от {LatestKnownVersionReleaseDate}.");

        if (StringComparer.Ordinal.Equals(detectedVersion.Trim(), TargetVersion))
            return new(GameDataFreshness.Current, $"Данные базы соответствуют версии {TargetVersion}.");

        return new(
            GameDataFreshness.VersionMismatch,
            $"База {TargetVersion}, обнаруженная версия игры {detectedVersion.Trim()}. " +
            "Соответствие игровых данных не подтверждено.");
    }
}

using PhasmoSoloXP.Core.Game;

namespace PhasmoSoloXP.Core.Rooms;

public sealed record MapProfile(
    string Name,
    bool IsRestrictedVariant,
    string DataNote);

public static class MapDatabase
{
    public const string SourceVersion = GameVersionInfo.TargetVersion;
    public const int BaseMapCount = GameVersionInfo.ExpectedBaseMapCount;

    public static IReadOnlyList<MapProfile> Profiles { get; } =
    [
        new("6 Tanglewood Drive", false, "Базовая локация."),
        new("10 Ridgeview Court", false, "Базовая локация."),
        new("13 Willow Street", false, "Базовая локация."),
        new("42 Edgefield Road", false, "Переработана в 0.21.0.0; официально подтверждены изменения кухни и подвала."),
        new("Bleasdale Farmhouse", false, "Базовая локация."),
        new("Brownstone High School", false, "Базовая локация."),
        new("Camp Woodwind", false, "Базовая локация."),
        new("Grafton Farmhouse", false, "Базовая локация."),
        new("Maple Lodge Campsite", false, "Базовая локация."),
        new("Nell's Diner", false, "Базовая локация."),
        new("Point Hope", false, "Базовая локация."),
        new("Prison", false, "Базовая локация."),
        new("Sunny Meadows Mental Institution", false, "Базовая локация."),
        new("Sunny Meadows Restricted", true, "Ограниченный вариант локации."),
        new("Brownstone High School Restricted", true, "Ограниченный вариант локации."),
        new("Point Hope Restricted", true, "Ограниченный вариант локации."),
        new("Prison Restricted", true, "Ограниченный вариант локации.")
    ];

    public static IReadOnlyList<string> Maps { get; } =
        Profiles.Select(profile => profile.Name).ToArray();
}

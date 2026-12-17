namespace PhasmoSoloXP.Core.Rooms;

public sealed record RoomDatabaseEntry(
    string MapName,
    IReadOnlyList<string> VerifiedRoomNames,
    bool HasVerifiedRoomPlan,
    string Note);

public static class RoomDatabase
{
    public static IReadOnlyList<RoomDatabaseEntry> Entries { get; } =
        MapDatabase.Profiles.Select(map => new RoomDatabaseEntry(
            map.Name,
            [],
            false,
            map.Name == "42 Edgefield Road"
                ? "Kinetic Games подтверждает переработку кухни и подвала, но официальный патчноут не перечисляет названия и связи всех комнат. Используйте ручное динамическое исследование."
                : "Проверенная версия 0.21.0.0 room-by-room схема не включена; названия и маршруты вручную не предполагаются."))
        .ToArray();

    public static RoomDatabaseEntry? Find(string? mapName) =>
        string.IsNullOrWhiteSpace(mapName)
            ? null
            : Entries.FirstOrDefault(entry =>
                StringComparer.OrdinalIgnoreCase.Equals(entry.MapName, mapName.Trim()));
}

namespace PhasmoSoloXP.Core.Rooms;

public sealed class MapManager
{
    private readonly Dictionary<string, Dictionary<string, HashSet<string>>> _maps =
        new(StringComparer.OrdinalIgnoreCase);

    public void RecordPassage(string map, string fromRoom, string toRoom)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(map);
        ArgumentException.ThrowIfNullOrWhiteSpace(fromRoom);
        ArgumentException.ThrowIfNullOrWhiteSpace(toRoom);
        if (StringComparer.OrdinalIgnoreCase.Equals(fromRoom.Trim(), toRoom.Trim()))
            throw new ArgumentException("A passage must connect two different rooms.");

        if (!_maps.TryGetValue(map.Trim(), out var rooms))
            _maps[map.Trim()] = rooms = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        var from = fromRoom.Trim();
        var to = toRoom.Trim();
        if (!rooms.TryGetValue(from, out var fromConnections))
            rooms[from] = fromConnections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!rooms.TryGetValue(to, out var toConnections))
            rooms[to] = toConnections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        fromConnections.Add(to);
        toConnections.Add(from);
    }

    public IReadOnlyList<string> GetKnownRooms(string map) =>
        _maps.TryGetValue(map, out var rooms)
            ? rooms.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray()
            : [];

    public IReadOnlyList<string>? FindKnownRoute(string map, string fromRoom, string toRoom)
    {
        if (!_maps.TryGetValue(map, out var rooms) ||
            !rooms.ContainsKey(fromRoom) ||
            !rooms.ContainsKey(toRoom))
            return null;

        var queue = new Queue<string>();
        var previous = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            [fromRoom] = null
        };
        queue.Enqueue(fromRoom);
        while (queue.TryDequeue(out var current))
        {
            if (StringComparer.OrdinalIgnoreCase.Equals(current, toRoom))
                break;
            foreach (var next in rooms[current])
            {
                if (previous.TryAdd(next, current))
                    queue.Enqueue(next);
            }
        }

        if (!previous.ContainsKey(toRoom))
            return null;
        var route = new List<string>();
        for (string? room = toRoom; room is not null; room = previous[room])
            route.Add(room);
        route.Reverse();
        return route;
    }
}

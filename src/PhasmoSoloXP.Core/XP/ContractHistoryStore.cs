using System.Text.Json;

namespace PhasmoSoloXP.Core.XP;

public sealed class ContractHistoryStore
{
    private readonly string _path;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public ContractHistoryStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public async Task<IReadOnlyList<ContractRecord>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path))
            return [];

        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<ContractRecord>>(
                   stream, JsonOptions, cancellationToken)
               ?? [];
    }

    public async Task SaveAsync(
        IEnumerable<ContractRecord> records,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(records);
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var temporaryPath = _path + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, records.ToArray(), JsonOptions, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        File.Move(temporaryPath, _path, overwrite: true);
    }
}

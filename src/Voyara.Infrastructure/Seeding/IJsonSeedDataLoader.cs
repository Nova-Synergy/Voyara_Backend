namespace Voyara.Infrastructure.Seeding;

/// <summary>Loads JSON seed records from the configured seed-data directory.</summary>
public interface IJsonSeedDataLoader
{
    /// <summary>
    /// Loads a JSON array from a path relative to the seed-data directory. A missing optional file is empty.
    /// </summary>
    Task<IReadOnlyList<T>> LoadAsync<T>(
        string relativePath,
        bool required = true,
        CancellationToken cancellationToken = default);

    /// <summary>Deserializes a JSON array and associates any format error with its source file.</summary>
    IReadOnlyList<T> Deserialize<T>(string json, string source);
}

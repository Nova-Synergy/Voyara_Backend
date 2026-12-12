using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Voyara.Infrastructure.Seeding;

/// <summary>System.Text.Json based reader for development seed records.</summary>
public sealed class JsonSeedDataLoader : IJsonSeedDataLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly string _seedDataDirectory;
    private readonly ILogger<JsonSeedDataLoader> _logger;

    public JsonSeedDataLoader(ILogger<JsonSeedDataLoader> logger)
        : this(Path.Combine(AppContext.BaseDirectory, "SeedData"), logger)
    {
    }

    /// <summary>Creates a reader rooted at an explicit directory, primarily for focused tests.</summary>
    public JsonSeedDataLoader(string seedDataDirectory, ILogger<JsonSeedDataLoader> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seedDataDirectory);
        _seedDataDirectory = Path.GetFullPath(seedDataDirectory);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<T>> LoadAsync<T>(
        string relativePath,
        bool required = true,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);
        if (!File.Exists(fullPath))
        {
            if (!required)
            {
                _logger.LogDebug("Optional development seed file {SeedFile} is missing; skipping it.", relativePath);
                return Array.Empty<T>();
            }

            throw new FileNotFoundException(
                $"Required development seed file '{relativePath}' was not found under the seed-data directory.",
                fullPath);
        }

        try
        {
            var json = await File.ReadAllTextAsync(fullPath, cancellationToken);
            var records = Deserialize<T>(json, relativePath);
            _logger.LogInformation("Loaded {RecordCount} records from development seed file {SeedFile}.",
                records.Count, relativePath);
            return records;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (IOException exception)
        {
            throw new InvalidDataException(
                $"Could not read development seed file '{relativePath}'.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<T> Deserialize<T>(string json, string source)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, SerializerOptions)
                   ?? throw new JsonException("The JSON document must contain an array.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Development seed file '{source}' contains invalid JSON or a record with an invalid shape.",
                exception);
        }
    }

    private string ResolvePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        if (Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException("Seed file paths must be relative to the seed-data directory.",
                nameof(relativePath));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_seedDataDirectory, relativePath));
        var directoryPrefix = _seedDataDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? _seedDataDirectory
            : _seedDataDirectory + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Seed file paths must remain inside the seed-data directory.",
                nameof(relativePath));
        }

        return fullPath;
    }
}

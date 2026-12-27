using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResumeAgad.Core.Storage;

/// <summary>
/// Keeps the user's information in one file, with copies of earlier saves beside it.
/// Methods throw IOException or UnauthorizedAccessException when Windows cannot read or write the files.
/// </summary>
public class DataStore(string folder)
{
    // The last save from each of this many earlier days is kept.
    private const int DailyCopies = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _copiesFolder = Path.Combine(folder, "copies");

    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ResumeAgad");

    public string FilePath { get; } = Path.Combine(folder, "data.json");

    public LoadResult Load()
    {
        if (File.Exists(FilePath))
            return Read(FilePath) ?? new LoadResult.Damaged(FindNewestCopy());

        return FindNewestCopy() is { } copy ? new LoadResult.Damaged(copy) : new LoadResult.NothingSaved();
    }

    public void Save(SavedData data)
    {
        Directory.CreateDirectory(folder);

        // A damaged file is not copied, so it cannot replace a good copy.
        var current = File.Exists(FilePath) ? Read(FilePath) : null;
        if (current is LoadResult.FromNewerVersion)
            throw new InvalidOperationException("A newer version of the app saved the file, so it must not be replaced.");
        if (current is LoadResult.Loaded)
            KeepCopies();

        // The new file is written in full before it takes the old one's place, so a failure leaves the old one whole.
        var unfinishedPath = FilePath + ".tmp";
        using (var file = File.Create(unfinishedPath))
        {
            JsonSerializer.Serialize(file, data with { Version = SavedData.CurrentVersion }, JsonOptions);
            file.Flush(flushToDisk: true);
        }

        File.Move(unfinishedPath, FilePath, overwrite: true);
    }

    /// <summary>Renames a damaged file, so that a new one can be saved and nothing in the old one is lost.</summary>
    public void SetAsideDamagedFile()
    {
        if (File.Exists(FilePath))
            File.Move(FilePath, Path.Combine(folder, $"damaged-{DateTime.Now:yyyy-MM-dd-HHmmss}.json"), overwrite: true);
    }

    // Null means the file is damaged.
    private static LoadResult? Read(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            using var json = JsonDocument.Parse(file);

            // The version comes first, because the rest of a newer file may have a shape this version does not know.
            var version = json.RootElement.GetProperty(nameof(SavedData.Version)).GetInt32();
            if (version > SavedData.CurrentVersion)
                return new LoadResult.FromNewerVersion();

            return json.Deserialize<SavedData>(JsonOptions) is { } data ? new LoadResult.Loaded(data) : null;
        }
        catch (Exception error) when (
            error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private SavedCopy? FindNewestCopy()
    {
        if (!Directory.Exists(_copiesFolder))
            return null;

        return Directory.GetFiles(_copiesFolder, "*.json")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(path => Read(path) is LoadResult.Loaded loaded
                ? new SavedCopy(loaded.Data, File.GetLastWriteTime(path))
                : null)
            .FirstOrDefault(copy => copy is not null);
    }

    // Keeps the save before this one, and the last save from each earlier day.
    private void KeepCopies()
    {
        Directory.CreateDirectory(_copiesFolder);
        File.Copy(FilePath, Path.Combine(_copiesFolder, "previous.json"), overwrite: true);

        var savedOn = File.GetLastWriteTime(FilePath).Date;
        if (savedOn == DateTime.Today)
            return;

        File.Copy(FilePath, Path.Combine(_copiesFolder, $"day-{savedOn:yyyy-MM-dd}.json"), overwrite: true);
        foreach (var oldCopy in Directory.GetFiles(_copiesFolder, "day-*.json").OrderDescending().Skip(DailyCopies))
            File.Delete(oldCopy);
    }
}

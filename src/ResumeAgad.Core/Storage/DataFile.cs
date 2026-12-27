using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResumeAgad.Core.Storage;

/// <summary>Reads and writes a file that holds everything the app saves.</summary>
internal static class DataFile
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Null means the file is damaged, or is not one of the app's files.</summary>
    public static LoadResult? Read(string path)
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

    public static void Write(string path, SavedData data)
    {
        // The new file is written in full before it takes the old one's place, so a failure leaves the old one whole.
        var unfinishedPath = path + ".tmp";
        try
        {
            using (var file = File.Create(unfinishedPath))
            {
                JsonSerializer.Serialize(file, data with { Version = SavedData.CurrentVersion }, JsonOptions);
                file.Flush(flushToDisk: true);
            }

            File.Move(unfinishedPath, path, overwrite: true);
        }
        catch
        {
            File.Delete(unfinishedPath);
            throw;
        }
    }
}

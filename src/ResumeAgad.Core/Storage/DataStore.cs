namespace ResumeAgad.Core.Storage;

/// <summary>
/// Keeps the user's information in one file, with copies of earlier saves beside it.
/// Methods throw IOException or UnauthorizedAccessException when Windows cannot read or write the files.
/// </summary>
public class DataStore(string folder)
{
    // The last save from each of this many earlier days is kept.
    private const int DailyCopies = 10;

    private readonly string _copiesFolder = Path.Combine(folder, "copies");

    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ResumeAgad");

    public string FilePath { get; } = Path.Combine(folder, "data.json");

    public LoadResult Load()
    {
        if (File.Exists(FilePath))
            return DataFile.Read(FilePath) ?? new LoadResult.Damaged(FindNewestCopy());

        return FindNewestCopy() is { } copy ? new LoadResult.Damaged(copy) : new LoadResult.NothingSaved();
    }

    public void Save(SavedData data)
    {
        Directory.CreateDirectory(folder);

        // A damaged file is not copied, so it cannot replace a good copy.
        var current = File.Exists(FilePath) ? DataFile.Read(FilePath) : null;
        if (current is LoadResult.FromNewerVersion)
            throw new InvalidOperationException("A newer version of the app saved the file, so it must not be replaced.");
        if (current is LoadResult.Loaded)
            KeepCopies();

        DataFile.Write(FilePath, data);
    }

    /// <summary>Renames a damaged file, so that a new one can be saved and nothing in the old one is lost.</summary>
    public void SetAsideDamagedFile()
    {
        if (File.Exists(FilePath))
            File.Move(FilePath, Path.Combine(folder, $"damaged-{DateTime.Now:yyyy-MM-dd-HHmmss}.json"), overwrite: true);
    }

    private SavedCopy? FindNewestCopy()
    {
        if (!Directory.Exists(_copiesFolder))
            return null;

        return Directory.GetFiles(_copiesFolder, "*.json")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(path => DataFile.Read(path) is LoadResult.Loaded loaded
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

namespace ResumeAgad.Core.Storage;

/// <summary>
/// A copy of everything the app saves, in a file the user keeps wherever they choose.
/// Methods throw IOException or UnauthorizedAccessException when Windows cannot read or write the file.
/// </summary>
public static class Backup
{
    public static string SuggestFileName(DateTime day) => $"ResumeAgad backup {day:yyyy-MM-dd}.json";

    public static void Save(string path, SavedData data) => DataFile.Write(path, data);

    /// <summary>Null means the file is not a backup, or is damaged.</summary>
    public static LoadResult? Load(string path) => DataFile.Read(path);
}

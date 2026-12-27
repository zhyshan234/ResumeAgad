namespace ResumeAgad.Core.Storage;

/// <summary>What was found when the app looked for the user's saved information.</summary>
public abstract record LoadResult
{
    /// <summary>Nothing has been saved on this PC yet.</summary>
    public sealed record NothingSaved : LoadResult;

    public sealed record Loaded(SavedData Data) : LoadResult;

    /// <summary>The file cannot be read, or is missing although copies of it exist.</summary>
    /// <param name="NewestCopy">The newest copy that can be read, or null if there is none.</param>
    public sealed record Damaged(SavedCopy? NewestCopy) : LoadResult;

    /// <summary>A newer version of the app saved the file, so this version cannot read all of it.</summary>
    public sealed record FromNewerVersion : LoadResult;
}

/// <summary>An earlier save that was kept in case the file is damaged.</summary>
public record SavedCopy(SavedData Data, DateTime SavedAt);

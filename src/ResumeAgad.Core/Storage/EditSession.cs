namespace ResumeAgad.Core.Storage;

/// <summary>The user's information while the app is open. Changes stay here until they are saved, even if a save fails.</summary>
public class EditSession(DataStore store, SavedData data)
{
    public SavedData Data { get; private set; } = data;

    public bool HasUnsavedChanges { get; private set; }

    public event Action? Changed;

    public void ChangeProfile(Func<Profile, Profile> change)
    {
        Data = Data with { Profile = change(Data.Profile) };
        HasUnsavedChanges = true;
        Changed?.Invoke();
    }

    /// <summary>Saves any changes. False means Windows could not write the file, so it is worth trying again later.</summary>
    public bool TrySave()
    {
        if (!HasUnsavedChanges)
            return true;

        try
        {
            store.Save(Data);
            HasUnsavedChanges = false;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

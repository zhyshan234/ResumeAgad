namespace ResumeAgad.Core.Storage;

/// <summary>
/// The user's information while the app is open. Changes stay here until they are saved, even if a save fails.
/// They can be undone until the app closes.
/// </summary>
/// <param name="store">Where changes are saved, or null for the example, which is never saved.</param>
public class EditSession(DataStore? store, SavedData data)
{
    // The data never changes in place, so each step can keep all of it and share the parts that stayed the same.
    private readonly Stack<SavedData> _undoSteps = new();
    private readonly Stack<SavedData> _redoSteps = new();
    private string? _typingIn;

    public SavedData Data { get; private set; } = data;

    public bool HasUnsavedChanges { get; private set; }

    public bool CanUndo => _undoSteps.Count > 0;

    public bool CanRedo => _redoSteps.Count > 0;

    public event Action? Changed;

    /// <param name="typingIn">Names the box being typed in, if any. Typing in the same box again is part of the same step.</param>
    public void ChangeProfile(Func<Profile, Profile> change, string? typingIn = null) =>
        Change(Data with { Profile = change(Data.Profile) }, typingIn);

    /// <param name="typingIn">Names the box being typed in, if any. Typing in the same box again is part of the same step.</param>
    public void ChangeSection(string id, Func<Section, Section> change, string? typingIn = null) =>
        Change(Data.ChangeSection(id, change), typingIn);

    public void AddSection(Section section) => Change(Data.AddSection(section));

    public void DeleteSection(string id) => Change(Data.DeleteSection(id));

    /// <summary>Changes what one resume shows. The saved information stays the same.</summary>
    /// <param name="typingIn">Names the box being typed in, if any. Typing in the same box again is part of the same step.</param>
    public void ChangeResume(string id, Func<Resume, Resume> change, string? typingIn = null) =>
        Change(Data.ChangeResume(id, change), typingIn);

    /// <summary>Replaces everything with the data from a backup. Like any other change, this can be undone.</summary>
    public void Restore(SavedData backup) => Change(backup);

    public void Undo() => Step(_undoSteps, _redoSteps);

    public void Redo() => Step(_redoSteps, _undoSteps);

    private void Step(Stack<SavedData> from, Stack<SavedData> to)
    {
        if (from.Count == 0)
            return;

        to.Push(Data);
        _typingIn = null;
        Replace(from.Pop());
    }

    private void Change(SavedData data, string? typingIn = null)
    {
        if (typingIn is null || typingIn != _typingIn)
            _undoSteps.Push(Data);

        _redoSteps.Clear();
        _typingIn = typingIn;
        Replace(data);
    }

    private void Replace(SavedData data)
    {
        Data = data;
        HasUnsavedChanges = store is not null;
        Changed?.Invoke();
    }

    /// <summary>Saves any changes. False means Windows could not write the file, so it is worth trying again later.</summary>
    public bool TrySave()
    {
        if (store is null || !HasUnsavedChanges)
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

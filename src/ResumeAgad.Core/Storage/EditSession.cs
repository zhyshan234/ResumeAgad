using ResumeAgad.Core.Matching;

namespace ResumeAgad.Core.Storage;

/// <summary>
/// The user's information while the app is open. Changes stay here until they are saved, even if a save fails.
/// They can be undone until the app closes.
/// </summary>
/// <param name="store">Where changes are saved, or null for the example, which is never saved.</param>
/// <param name="clock">Tells when a resume is changed. Tests pass their own.</param>
public class EditSession(DataStore? store, SavedData data, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;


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
        Change(
            Data.ChangeResume(id, resume => change(resume) with { ChangedAt = _clock.GetLocalNow() }) with { LastUsedResumeId = id },
            typingIn);

    /// <summary>Changes the job posting kept with a resume. Pasting, or removing a lot at once, is a step of its own, so undo can bring back what it replaced.</summary>
    public void ChangeJobPosting(string id, string text)
    {
        // One key adds or removes two characters at most, such as Enter.
        var isTyping = Math.Abs(text.Length - Data.FindResume(id)!.JobPosting.Length) <= 2;
        ChangeResume(id, resume => resume with { JobPosting = text }, isTyping ? $"{id} job posting" : null);
    }

    /// <summary>Makes a resume that shows everything, or a copy of another one, and opens it.</summary>
    /// <param name="name">What to call it. If this is blank, it gets a numbered name.</param>
    /// <param name="copyOf">The ID of the resume to copy, or null to start with everything.</param>
    public void AddResume(string name = "", string? copyOf = null)
    {
        var id = Guid.NewGuid().ToString();
        Change(Data.AddResume(id, name, _clock.GetLocalNow(), copyOf) with { LastUsedResumeId = id });
    }

    /// <summary>Makes a resume that follows an example, and opens it. This can add sections, but the other resumes stay as they are.</summary>
    /// <param name="name">What to call it. If this is blank, it gets a numbered name.</param>
    /// <param name="copyOf">The ID of the resume whose choices to start with, or null to start with everything.</param>
    public void AddResume(LayoutMatch match, string name = "", string? copyOf = null)
    {
        var id = Guid.NewGuid().ToString();
        Change(match.AddResume(Data, id, name, _clock.GetLocalNow(), copyOf) with { LastUsedResumeId = id });
    }

    /// <summary>Deletes a resume, but not the last one, because the editor always has one open. The saved information stays the same.</summary>
    public void DeleteResume(string id)
    {
        if (Data.Resumes.Count > 1)
            Change(Data.DeleteResume(id));
    }

    /// <summary>Remembers which resume is open. This changes nothing in it, so it is not a step to undo.</summary>
    public void OpenResume(string id)
    {
        if (id == Data.LastUsedResume.Id)
            return;

        // Typing in the same box of another resume is another step.
        _typingIn = null;
        Replace(Data with { LastUsedResumeId = id });
    }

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
        Replace(KeepResumeOpen(Data, from.Pop()));
    }

    // Undo and redo open the resume they change. Otherwise the open one stays open, unless the step removes it.
    private static SavedData KeepResumeOpen(SavedData before, SavedData now)
    {
        // Adding one from an example can also change what the others hide, but that is not what the step was for.
        var changed = now.Resumes.Count == before.Resumes.Count
            ? now.Resumes.Find(resume => before.FindResume(resume.Id) is { } old && old != resume)
            : null;
        var openId = changed?.Id ?? before.LastUsedResumeId;
        return openId == now.LastUsedResumeId || now.FindResume(openId) is null ? now : now with { LastUsedResumeId = openId };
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

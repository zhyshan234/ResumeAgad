using System.ComponentModel;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

/// <summary>One box to type in. Every change to its text is passed on right away.</summary>
public class TextField(string label, string text, Action<string> change) : INotifyPropertyChanged
{
    private string _text = text;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Label { get; } = label;

    /// <summary>False for text the resume leaves out, so its characters do not matter.</summary>
    public bool IsOnResume { get; init; } = true;

    /// <summary>True for a sentence or more, which gets a taller box that grows with the text.</summary>
    public bool IsLong { get; init; }

    /// <summary>False when a title above the box already says what it is for. Screen readers still read the label.</summary>
    public bool ShowsLabel { get; init; } = true;

    /// <summary>True for text that is not saved, so the app's undo does not cover it.</summary>
    public bool HasOwnUndo { get; init; }

    /// <summary>Shows text that was changed outside this box, such as by undo.</summary>
    public void Show(string saved)
    {
        if (saved == _text)
            return;

        _text = saved;
        AnnounceText();
    }

    public string Text
    {
        get => _text;
        set
        {
            if (value == _text)
                return;

            _text = value;
            change(value);
            AnnounceText();
        }
    }

    /// <summary>Names the characters the resume cannot show, or is empty.</summary>
    public string Warning
    {
        get
        {
            var missing = IsOnResume ? ResumeFonts.FindMissingCharacters(Text) : [];
            return missing.Count == 0 ? "" : $"The resume's font cannot show: {string.Join("  ", missing)}";
        }
    }

    private void AnnounceText()
    {
        PropertyChanged?.Invoke(this, new(nameof(Text)));
        PropertyChanged?.Invoke(this, new(nameof(Warning)));
    }
}

/// <summary>Changes one saved thing, such as a job. Typing in the same box again is part of the same undo step.</summary>
public delegate void ChangeSaved<T>(Func<T, T> change, string? typingIn = null);

/// <summary>One text in a saved thing, such as a job's dates: its label, and how to read and change it.</summary>
public record SavedText<T>(string Label, Func<T, string> Read, Func<T, string, T> Change)
{
    public bool IsLong { get; init; }
    public bool IsOnResume { get; init; } = true;

    /// <param name="id">The ID of the saved thing.</param>
    public TextField FieldFor(string id, T saved, ChangeSaved<T> change) =>
        new(Label, Read(saved), text => change(thing => Change(thing, text), typingIn: $"{id} {Label}"))
        {
            IsLong = IsLong,
            IsOnResume = IsOnResume,
        };
}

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

    public string Text
    {
        get => _text;
        set
        {
            if (value == _text)
                return;

            _text = value;
            change(value);
            PropertyChanged?.Invoke(this, new(nameof(Text)));
            PropertyChanged?.Invoke(this, new(nameof(Warning)));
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
}

using System.ComponentModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Matching;

namespace ResumeAgad.App;

/// <summary>A saved section that can fill a heading of an example, or a new one if there is no ID.</summary>
public record SectionOption(string Name, string? SectionId)
{
    // Screen readers and typing a letter to jump to an option both use this.
    public override string ToString() => Name;
}

/// <summary>One heading that was found in an example, with what the user can correct about it.</summary>
public class MatchRow : INotifyPropertyChanged
{
    private static readonly SectionOption NewSection = new("A new section", null);

    private readonly Action _changed;

    /// <param name="headingAbove">The heading of the example that this one shares, if it does.</param>
    public MatchRow(MatchedSection section, string headingAbove, Action changed)
    {
        _changed = changed;
        Section = section;
        Name = section.SharesHeading ? $"Also under {headingAbove}" : section.Title == "" ? "Opening paragraph" : section.Title;
        Heading = new TextField("Heading", section.Title, text => Change(Section with { Title = text })) { HasOwnUndo = true };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MatchedSection Section { get; private set; }

    /// <summary>What the example calls it. This stays the same when the user renames the heading.</summary>
    public string Name { get; }

    public TextField Heading { get; }

    public IReadOnlyList<SectionOption> Options { get; private set; } = [];

    /// <summary>Why the preview does not show this heading, or empty.</summary>
    public string Note { get; private set; } = "";

    public bool IsUsed
    {
        get => Section.IsUsed;
        set => Change(Section with { IsUsed = value });
    }

    /// <summary>Whether it goes in the side column.</summary>
    public bool IsInSide
    {
        get => Section.IsInSide;
        set => Change(Section with { IsInSide = value });
    }

    /// <summary>Whether the look has a side column to choose.</summary>
    public bool HasSide { get; private set; }

    public SectionOption? Chosen
    {
        get => Options.FirstOrDefault(option => option.SectionId == Section.SectionId);
        set
        {
            // The list has no choice for a moment while its options are replaced.
            if (value is not null)
                Change(Section with { SectionId = value.SectionId });
        }
    }

    /// <summary>Makes the options match the saved sections, which can change while the example is open.</summary>
    public void ShowOptions(SavedData data)
    {
        SectionOption[] options =
        [
            .. data.Sections.Select(section => new SectionOption(string.IsNullOrWhiteSpace(section.Title) ? "New section" : section.Title, section.Id)),
            NewSection,
        ];
        if (options.SequenceEqual(Options))
            return;

        if (data.Sections.TrueForAll(section => section.Id != Section.SectionId))
            Section = Section with { SectionId = null };
        Options = options;
        Announce(nameof(Options));
        Announce(nameof(Chosen));
    }

    public void ShowSide(bool hasSide)
    {
        HasSide = hasSide;
        Announce(nameof(HasSide));
    }

    public void ShowNote(string note)
    {
        Note = note;
        Announce(nameof(Note));
    }

    private void Change(MatchedSection section)
    {
        if (section == Section)
            return;

        Section = section;
        Announce(nameof(IsUsed));
        Announce(nameof(IsInSide));
        _changed();
    }

    private void Announce(string property) => PropertyChanged?.Invoke(this, new(property));
}

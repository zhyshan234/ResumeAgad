using System.ComponentModel;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>One option for part of a resume's look, such as a font.</summary>
public record LookOption(string Name, Func<ResumeLook, ResumeLook> Choose)
{
    public bool IsChosenIn(ResumeLook look) => Choose(look) == look;

    // Screen readers and typing a letter to jump to an option both use this.
    public override string ToString() => Name;
}

/// <summary>A list where the user picks one part of a resume's look.</summary>
public class LookChoice(string label, params IReadOnlyList<LookOption> options) : INotifyPropertyChanged
{
    private LookOption? _chosen;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Runs when the user picks another option.</summary>
    public event Action<LookOption>? Picked;

    public string Label { get; } = label;
    public IReadOnlyList<LookOption> Options { get; } = options;

    public LookOption? Chosen
    {
        get => _chosen;
        set
        {
            if (value is null || value == _chosen)
                return;

            _chosen = value;
            Picked?.Invoke(value);
        }
    }

    /// <summary>The parts of the look that change the whole page, in the order the screen shows them.</summary>
    public static IReadOnlyList<LookChoice> CreateForPage() =>
    [
        new("Font",
            new("Times style", look => look with { Font = ResumeFont.Serif }),
            new("Arial style", look => look with { Font = ResumeFont.Sans })),
        new("Text size",
            [.. ResumeLook.TextSizes.Select(size => new LookOption($"{size} pt", look => look with { TextSize = size }))]),
        new("Line spacing",
            new("Tight", look => look with { LineSpacing = LineSpacing.Tight }),
            new("Normal", look => look with { LineSpacing = LineSpacing.Normal }),
            new("Roomy", look => look with { LineSpacing = LineSpacing.Roomy })),
        new("Margins",
            new("Narrow", look => look with { Margins = Margins.Narrow }),
            new("Normal", look => look with { Margins = Margins.Normal }),
            new("Wide", look => look with { Margins = Margins.Wide })),
        new("Heading color",
            new("Black, blue links", look => look with { HeadingColor = HeadingColor.Black }),
            new("Navy", look => look with { HeadingColor = HeadingColor.Navy }),
            new("Maroon", look => look with { HeadingColor = HeadingColor.Maroon }),
            new("Teal", look => look with { HeadingColor = HeadingColor.Teal })),
        new("Columns",
            new("One", look => look with { SideColumn = SideColumn.None }),
            new("Two, side on right", look => look with { SideColumn = SideColumn.Right }),
            new("Two, side on left", look => look with { SideColumn = SideColumn.Left })),
        new("Design of sections",
            new("Plain", look => look with { SectionDesign = SectionDesign.Open }),
            new("Titles on colored bands", look => look with { SectionDesign = SectionDesign.Bands }),
            new("A box around each", look => look with { SectionDesign = SectionDesign.Boxes })),
        new("Paper size",
            new("A4", look => look with { PaperSize = PaperSize.A4 }),
            new("Letter", look => look with { PaperSize = PaperSize.Letter })),
    ];

    /// <summary>The parts of the look that change the name, section titles and entries, in the order the screen shows them.</summary>
    public static IReadOnlyList<LookChoice> CreateForHeadings() =>
    [
        new("Name and contact details",
            new("Centered", look => look with { NamePosition = TextPosition.Centered }),
            new("On the left", look => look with { NamePosition = TextPosition.Left })),
        new("Name letters",
            new("CAPITALS", look => look with { NameInCapitals = true }),
            new("As typed", look => look with { NameInCapitals = false })),
        new("Name size",
            new("Usual", look => look with { NameIsLarge = false }),
            new("Large", look => look with { NameIsLarge = true })),
        new("Name in bold",
            new("Yes", look => look with { NameInBold = true }),
            new("No", look => look with { NameInBold = false })),
        new("Behind the name",
            new("Nothing", look => look with { NameHasBanner = false }),
            new("A colored banner", look => look with { NameHasBanner = true })),
        new("Contact details",
            new("Under the name", look => look with { ContactBesideName = false }),
            new("Beside the name", look => look with { ContactBesideName = true })),
        new("Section titles",
            new("On the left", look => look with { TitlePosition = TextPosition.Left }),
            new("Centered", look => look with { TitlePosition = TextPosition.Centered })),
        new("Section title letters",
            new("CAPITALS", look => look with { TitlesInCapitals = true }),
            new("As typed", look => look with { TitlesInCapitals = false })),
        new("Line under section titles",
            new("Yes", look => look with { TitlesHaveLines = true }),
            new("No", look => look with { TitlesHaveLines = false })),
        new("Dates",
            new("On the right", look => look with { DatesOnLeft = false }),
            new("On the left", look => look with { DatesOnLeft = true })),
        new("First in each job or degree",
            new("Job title or degree", look => look with { OrganizationFirst = false }),
            new("Employer or school", look => look with { OrganizationFirst = true })),
    ];

    public bool Differs(ResumeLook before, ResumeLook now) => OptionIn(before) != OptionIn(now);

    /// <summary>Makes the list match the resume, such as after undo.</summary>
    public void Show(ResumeLook look)
    {
        _chosen = OptionIn(look);
        PropertyChanged?.Invoke(this, new(nameof(Chosen)));
    }

    // Null when the file holds a size that is not in the list.
    private LookOption? OptionIn(ResumeLook look) => Options.FirstOrDefault(option => option.IsChosenIn(look));
}

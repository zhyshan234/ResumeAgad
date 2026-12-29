using System.ComponentModel;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>One option for part of a resume's look, such as a font.</summary>
public record LookOption(string Name, Func<ResumeLook, ResumeLook> Choose)
{
    /// <summary>Whether this option can change the look. The colors of an example need an example, for one.</summary>
    public Predicate<ResumeLook> IsFor { get; init; } = _ => true;

    public bool IsChosenIn(ResumeLook look) => Choose(look) == look;

    // Screen readers and typing a letter to jump to an option both use this.
    public override string ToString() => Name;
}

/// <summary>A list where the user picks one part of a resume's look.</summary>
public class LookChoice(string label, params IReadOnlyList<LookOption> options) : INotifyPropertyChanged
{
    private readonly IReadOnlyList<LookOption> _all = options;
    private LookOption? _chosen;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Runs when the user picks another option.</summary>
    public event Action<LookOption>? Picked;

    public string Label { get; } = label;

    /// <summary>The options that can change the look shown now.</summary>
    public IReadOnlyList<LookOption> Options { get; private set; } = options;

    /// <summary>Whether there is anything to choose, which there is not for a side column that the look does not have.</summary>
    public bool IsUseful => Options.Count > 0;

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
        new("Colors",
            new("From the example", look => look with { UsesExampleColors = true }) { IsFor = look => look.ExampleColors is not null },
            new("Black, blue links", look => look with { HeadingColor = HeadingColor.Black, UsesExampleColors = false }),
            new("Navy", look => look with { HeadingColor = HeadingColor.Navy, UsesExampleColors = false }),
            new("Maroon", look => look with { HeadingColor = HeadingColor.Maroon, UsesExampleColors = false }),
            new("Teal", look => look with { HeadingColor = HeadingColor.Teal, UsesExampleColors = false })),
        new("Columns",
            new("One", look => look with { SideColumn = SideColumn.None }),
            new("Two, side on right", look => look with { SideColumn = SideColumn.Right }),
            new("Two, side on left", look => look with { SideColumn = SideColumn.Left })),
        new("Side column width",
            new("Narrow", look => look with { SideWidth = ResumeLook.SideWidths[0] }) { IsFor = HasSide },
            new("Usual", look => look with { SideWidth = ResumeLook.SideWidths[1] }) { IsFor = HasSide },
            new("Wide", look => look with { SideWidth = ResumeLook.SideWidths[2] }) { IsFor = HasSide },
            new("Half of the page", look => look with { SideWidth = ResumeLook.SideWidths[3] }) { IsFor = HasSide }),
        new("Behind the side column",
            new("Nothing", look => look with { SideIsColored = false }) { IsFor = HasSide },
            new("A color", look => look with { SideIsColored = true }) { IsFor = HasSide }),
        new("Design of sections",
            new("Plain", look => look with { SectionDesign = SectionDesign.Open }),
            new("Titles on colored bands", look => look with { SectionDesign = SectionDesign.Bands }),
            new("Titles on solid bars", look => look with { SectionDesign = SectionDesign.Bars }),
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
            new("Yes", look => look with { TitlesHaveLines = true }) { IsFor = HasPlainTitles },
            new("No", look => look with { TitlesHaveLines = false }) { IsFor = HasPlainTitles }),
        new("Dates",
            new("On the right", look => look with { DatesOnLeft = false }),
            new("On the left", look => look with { DatesOnLeft = true })),
        new("First in each job or degree",
            new("Job title or degree", look => look with { OrganizationFirst = false }),
            new("Employer or school", look => look with { OrganizationFirst = true })),
    ];

    private static bool HasSide(ResumeLook look) => look.SideColumn != SideColumn.None;

    // Bands and bars never have a line under their titles.
    private static bool HasPlainTitles(ResumeLook look) => look.SectionDesign is SectionDesign.Open or SectionDesign.Boxes;

    public bool Differs(ResumeLook before, ResumeLook now) => OptionIn(before) != OptionIn(now);

    /// <summary>Makes the list match the resume, such as after undo.</summary>
    public void Show(ResumeLook look)
    {
        var usable = _all.Where(option => option.IsFor(look)).ToList();
        if (!usable.SequenceEqual(Options))
        {
            // The list clears its choice while the options change, which is not a pick.
            _chosen = null;
            Options = usable;
            PropertyChanged?.Invoke(this, new(nameof(Options)));
            PropertyChanged?.Invoke(this, new(nameof(IsUseful)));
        }

        _chosen = OptionIn(look);
        PropertyChanged?.Invoke(this, new(nameof(Chosen)));
    }

    // Null when the file holds a size that is not in the list.
    private LookOption? OptionIn(ResumeLook look) => _all.FirstOrDefault(option => option.IsFor(look) && option.IsChosenIn(look));
}

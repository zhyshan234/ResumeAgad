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

    /// <summary>Every part of the look that can be changed, in the order the screen shows them.</summary>
    public static IReadOnlyList<LookChoice> CreateAll() =>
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

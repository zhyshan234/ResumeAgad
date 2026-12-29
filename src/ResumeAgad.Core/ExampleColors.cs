namespace ResumeAgad.Core;

/// <summary>The colors of the example that a resume follows. One that is null comes from the heading color.</summary>
// A file changed by hand could hold a text that is not a color.
public record ExampleColors
{
    /// <summary>The color of section titles and lines.</summary>
    public string Heading { get; init => field = HexColor.IsValid(value) ? value : HexColor.Ink; } = HexColor.Ink;

    /// <summary>The color behind the name.</summary>
    public string? Banner { get; init => field = HexColor.IsValid(value) ? value : null; }

    /// <summary>The color behind section titles.</summary>
    public string? Band { get; init => field = HexColor.IsValid(value) ? value : null; }

    /// <summary>The color behind the side column.</summary>
    public string? Side { get; init => field = HexColor.IsValid(value) ? value : null; }
}

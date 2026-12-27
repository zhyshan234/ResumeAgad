using ResumeAgad.Core;

namespace ResumeAgad.Tests;

/// <summary>Looks for tests that must pass whatever the user picks.</summary>
public static class Looks
{
    private static readonly ResumeLook Original = new();

    /// <summary>The original look, each option on its own, and the looks that fit the most and the least on a page.</summary>
    public static IReadOnlyList<ResumeLook> All { get; } = [.. WithEachOption().Append(Tightest).Append(Roomiest).Distinct()];

    private static IEnumerable<ResumeLook> WithEachOption() =>
    [
        Original,
        .. Enum.GetValues<ResumeFont>().Select(font => Original with { Font = font }),
        .. ResumeLook.TextSizes.Select(size => Original with { TextSize = size }),
        .. Enum.GetValues<LineSpacing>().Select(spacing => Original with { LineSpacing = spacing }),
        .. Enum.GetValues<Margins>().Select(margins => Original with { Margins = margins }),
        .. Enum.GetValues<HeadingColor>().Select(color => Original with { HeadingColor = color }),
    ];

    public static ResumeLook Tightest => new()
    {
        TextSize = ResumeLook.TextSizes[0],
        LineSpacing = LineSpacing.Tight,
        Margins = Margins.Narrow,
    };

    public static ResumeLook Roomiest => new()
    {
        Font = ResumeFont.Sans,
        TextSize = ResumeLook.TextSizes[^1],
        LineSpacing = LineSpacing.Roomy,
        Margins = Margins.Wide,
        HeadingColor = HeadingColor.Maroon,
    };

    /// <summary>One row for each look, by its place in All. Test runners cannot list the looks themselves.</summary>
    public static TheoryData<int> Rows => [.. Enumerable.Range(0, All.Count)];
}

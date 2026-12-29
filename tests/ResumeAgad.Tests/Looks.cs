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
        Original with { PaperSize = PaperSize.Letter },
        Original with { NamePosition = TextPosition.Left },
        Original with { NameInCapitals = false },
        Original with { TitlePosition = TextPosition.Centered },
        Original with { TitlesInCapitals = false },
        Original with { TitlesHaveLines = false },
        Original with { OrganizationFirst = true },
        Original with { NameInBold = false },
        Original with { NameIsLarge = true },
        Original with { NameHasBanner = true },
        Original with { ContactBesideName = true, NamePosition = TextPosition.Left },
        Original with { DatesOnLeft = true },
        .. Enum.GetValues<SectionDesign>().Select(design => Original with { SectionDesign = design }),
        .. Enum.GetValues<SideColumn>().Select(side => Original with { SideColumn = side }),
        BandedColumns,
        BoxedColumns,
        ColoredColumns,
        EqualColumns,
        LeastLikeOriginal,
    ];

    /// <summary>The other option for everything that has only two.</summary>
    public static ResumeLook LeastLikeOriginal => new()
    {
        Font = ResumeFont.Sans,
        PaperSize = PaperSize.Letter,
        NamePosition = TextPosition.Left,
        NameInCapitals = false,
        TitlePosition = TextPosition.Centered,
        TitlesInCapitals = false,
        TitlesHaveLines = false,
        OrganizationFirst = true,
        NameInBold = false,
        NameIsLarge = true,
        DatesOnLeft = true,
    };

    public static ResumeLook BandedColumns => new()
    {
        HeadingColor = HeadingColor.Teal,
        SectionDesign = SectionDesign.Bands,
        SideColumn = SideColumn.Left,
        DatesOnLeft = true,
    };

    public static ResumeLook BoxedColumns => new()
    {
        Font = ResumeFont.Sans,
        HeadingColor = HeadingColor.Navy,
        NamePosition = TextPosition.Left,
        NameIsLarge = true,
        NameHasBanner = true,
        ContactBesideName = true,
        SectionDesign = SectionDesign.Boxes,
        SideColumn = SideColumn.Right,
        TitlesHaveLines = false,
    };

    public static ResumeLook ColoredColumns => new()
    {
        Font = ResumeFont.Sans,
        HeadingColor = HeadingColor.Navy,
        ExampleColors = new ExampleColors { Heading = "#23395b", Side = "#23395b" },
        UsesExampleColors = true,
        NamePosition = TextPosition.Left,
        ContactBesideName = true,
        SideColumn = SideColumn.Left,
        SideIsColored = true,
    };

    public static ResumeLook EqualColumns => new()
    {
        HeadingColor = HeadingColor.Maroon,
        NameHasBanner = true,
        SectionDesign = SectionDesign.Bars,
        SideColumn = SideColumn.Right,
        SideWidth = 0.5,
    };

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

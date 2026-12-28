using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>How a paragraph is placed in a Word file.</summary>
/// <param name="FirstLine">How much further right the first line starts. It is negative when a bullet hangs before the text.</param>
/// <param name="LineSpacing">Times the usual height of a line.</param>
/// <param name="LineAbove">The color of the line above the paragraph, if there is one.</param>
/// <param name="SkipsSpaceBetweenSame">Whether paragraphs of the same style have no space between them.</param>
internal record WordParagraphStyle(
    double Left = 0, double Right = 0, double FirstLine = 0, double Before = 0, double After = 0, double LineSpacing = 1,
    double? ExactLine = null, double? LeastLine = null, string Alignment = "left", string? LineAbove = null,
    string? LineBelow = null, string? Background = null, bool HasBullet = false, bool SkipsSpaceBetweenSame = false)
{
    /// <summary>The kinds of the tab stops, by how far they are from the left.</summary>
    public ImmutableSortedDictionary<double, string> Tabs { get; init; } = ImmutableSortedDictionary<double, string>.Empty;

    /// <summary>The same style with the settings that these change.</summary>
    /// <param name="levelOf">Finds the kind of list that a paragraph is in.</param>
    public WordParagraphStyle With(OpenXmlElement? settings, Func<NumberingProperties, Level?> levelOf)
    {
        if (settings is null)
            return this;

        var style = this;
        if (settings.GetFirstChild<NumberingProperties>() is { NumberingId: not null } numbering)
        {
            // Numbers are left out. In the file they are not part of the text either.
            var level = levelOf(numbering);
            style = style.WithIndent(level?.PreviousParagraphProperties?.Indentation) with
            {
                HasBullet = level?.NumberingFormat?.Val?.InnerText == "bullet",
            };
        }

        var spacing = settings.GetFirstChild<SpacingBetweenLines>();
        var borders = settings.GetFirstChild<ParagraphBorders>();
        var shading = settings.GetFirstChild<Shading>();
        style = style.WithIndent(settings.GetFirstChild<Indentation>()) with
        {
            Before = spacing?.Before.ToPoints() ?? Before,
            After = spacing?.After.ToPoints() ?? After,
            Alignment = settings.GetFirstChild<Justification>()?.Val?.InnerText ?? Alignment,
            LineAbove = borders?.TopBorder is { } above ? ColorOf(above) : LineAbove,
            LineBelow = borders?.BottomBorder is { } below ? ColorOf(below) : LineBelow,
            Background = shading is null ? Background : shading.Fill.ToHex(),
            SkipsSpaceBetweenSame = settings.GetFirstChild<ContextualSpacing>().IsOn() ?? SkipsSpaceBetweenSame,
            Tabs = WithTabs(settings.GetFirstChild<Tabs>()),
        };

        // This is in parts of 240 for a line, or in twentieths of a point when the height is given.
        var line = spacing?.Line?.InnerText;
        return line is null ? style : spacing!.LineRule?.InnerText switch
        {
            "exact" => style with { ExactLine = WordValues.ToPoints(line), LeastLine = null, LineSpacing = 1 },
            "atLeast" => style with { LeastLine = WordValues.ToPoints(line), ExactLine = null, LineSpacing = 1 },
            _ => style with { LineSpacing = WordValues.ToPoints(line, 240) ?? 1, ExactLine = null, LeastLine = null },
        };
    }

    /// <returns>Null when there is no line.</returns>
    public static string? ColorOf(BorderType? border) =>
        border?.Val?.InnerText is null or "nil" or "none" ? null : border.Color.ToHex() ?? "#000000";

    private WordParagraphStyle WithIndent(Indentation? indent) => indent is null ? this : this with
    {
        Left = indent.Left.ToPoints() ?? indent.Start.ToPoints() ?? Left,
        Right = indent.Right.ToPoints() ?? indent.End.ToPoints() ?? Right,
        FirstLine = -indent.Hanging.ToPoints() ?? indent.FirstLine.ToPoints() ?? FirstLine,
    };

    private ImmutableSortedDictionary<double, string> WithTabs(Tabs? tabs)
    {
        var stops = Tabs;
        foreach (var tab in tabs?.Elements<TabStop>() ?? [])
        {
            if (tab.Position.ToPoints() is not { } position)
                continue;

            var kind = tab.Val?.InnerText ?? "left";
            stops = kind is "clear" or "bar" ? stops.Remove(position) : stops.SetItem(position, kind);
        }

        return stops;
    }
}

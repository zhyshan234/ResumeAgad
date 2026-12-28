using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>A part of a Word file with its own page size, margins, columns and headers.</summary>
internal record WordSection(
    double Width, double Height, double MarginLeft, double MarginTop, double MarginRight, double MarginBottom,
    double HeaderTop, ImmutableList<(double Left, double Width)> Columns, bool StartsOnNewPage, bool HasOwnFirstHeader)
{
    private const double UsualMargin = 72;
    private const double UsualGap = 36;

    /// <summary>The headers of the section by kind, as ids in the file.</summary>
    public ImmutableDictionary<string, string> Headers { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <param name="before">The section before this one. Its headers stay unless this one has its own.</param>
    public static WordSection From(SectionProperties? settings, WordSection? before)
    {
        var size = settings?.GetFirstChild<PageSize>();
        var margins = settings?.GetFirstChild<PageMargin>();
        var width = size?.Width.ToPoints() is > 0 and var ownWidth ? ownWidth : 612;
        var height = size?.Height.ToPoints() is > 0 and var ownHeight ? ownHeight : 792;
        var left = margins?.Left.ToPoints() ?? UsualMargin;
        var right = margins?.Right.ToPoints() ?? UsualMargin;
        return new WordSection(
            width,
            height,
            left,
            // A margin below zero is one that the header can cover.
            Math.Abs(margins?.Top.ToPoints() ?? UsualMargin),
            right,
            Math.Abs(margins?.Bottom.ToPoints() ?? UsualMargin),
            margins?.Header.ToPoints() ?? UsualMargin / 2,
            ColumnsOf(settings?.GetFirstChild<Columns>(), left, Math.Max(width - left - right, UsualGap)),
            settings?.GetFirstChild<SectionType>()?.Val?.InnerText != "continuous",
            settings?.GetFirstChild<TitlePage>().IsOn() ?? false)
        {
            Headers = (before?.Headers ?? ImmutableDictionary<string, string>.Empty).SetItems(
                (settings?.Elements<HeaderReference>() ?? []).Where(header => header.Id?.Value is not null)
                    .Select(header => KeyValuePair.Create(header.Type?.InnerText ?? "default", header.Id!.Value!))),
        };
    }

    // Word makes the columns before a break on the same page equally long. Here the first one is filled first, which keeps
    // the order.
    private static ImmutableList<(double Left, double Width)> ColumnsOf(Columns? columns, double left, double width)
    {
        var own = columns?.Elements<Column>().ToList() ?? [];
        if (own.Count > 1 && columns!.EqualWidth?.InnerText is "0" or "false" or "off")
        {
            var next = left;
            var placed = ImmutableList.CreateBuilder<(double, double)>();
            foreach (var column in own)
            {
                var columnWidth = column.Width.ToPoints() ?? width / own.Count;
                placed.Add((next, columnWidth));
                next += columnWidth + (column.Space.ToPoints() ?? 0);
            }

            return placed.ToImmutable();
        }

        // Word allows up to 45.
        var count = (int)Math.Clamp(WordValues.ToPoints(columns?.ColumnCount?.InnerText, 1) ?? 1, 1, 45);
        var gap = columns?.Space.ToPoints() ?? UsualGap;
        var each = Math.Max((width - gap * (count - 1)) / count, 1);
        return [.. Enumerable.Range(0, count).Select(index => (left + index * (each + gap), each))];
    }
}

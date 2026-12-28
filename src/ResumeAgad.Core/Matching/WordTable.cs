using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>The columns, lines and colors of a table in a Word file.</summary>
internal class WordTable
{
    private const double UsualPad = 5.4;

    private readonly List<double> _columns;
    private readonly double _room;
    private readonly double _padLeft;
    private readonly double _padRight;
    private readonly TableBorders? _borders;
    private readonly string? _background;
    private readonly TableRow? _firstRow;
    private readonly TableRow? _lastRow;

    /// <param name="room">The width of the place that the table is in.</param>
    public WordTable(Table table, TableProperties? settings, WordStyles styles, double room)
    {
        _room = room;
        var grid = table.GetFirstChild<TableGrid>()?.Elements<GridColumn>() ?? [];
        _columns = [.. grid.Select(column => column.Width.ToPoints() ?? 0)];

        // Some programs write very small widths and let Word make the columns fit.
        var total = _columns.Sum();
        if (total < room / 4)
            _columns = [.. _columns.Select(width => total > 0 ? width * room / total : room / _columns.Count)];

        var pads = styles.TableSetting<TableCellMarginDefault>(settings);
        _padLeft = pads?.TableCellLeftMargin?.Width.ToPoints() ?? WidthOf(pads?.StartMargin) ?? UsualPad;
        _padRight = pads?.TableCellRightMargin?.Width.ToPoints() ?? WidthOf(pads?.EndMargin) ?? UsualPad;
        _borders = styles.TableSetting<TableBorders>(settings);
        _background = styles.TableSetting<Shading>(settings)?.Fill.ToHex();
        _firstRow = table.Elements<TableRow>().FirstOrDefault();
        _lastRow = table.Elements<TableRow>().LastOrDefault();
    }

    public double Width => _columns.Sum();

    public List<WordCell> CellsIn(TableRow row, IEnumerable<TableCell> elements)
    {
        List<WordCell> cells = [];
        var column = CountOf(row.TableRowProperties?.GetFirstChild<GridBefore>()?.Val, 0);
        var left = _columns.Take(column).Sum();
        foreach (var element in elements)
        {
            var settings = element.TableCellProperties;
            var span = CountOf(settings?.GridSpan?.Val, 1);
            var size = settings?.TableCellWidth;
            var width = size?.Width.ToPoints() is not > 0 ? _columns.Skip(column).Take(span).Sum()
                : size.Type?.InnerText is "dxa" or null ? size.Width.ToPoints()!.Value

                // These are parts of 5,000 for the whole width, or a number such as 50%.
                : size.Type.InnerText == "pct" ? _room * PartOf(size.Width!.InnerText!)
                : _columns.Skip(column).Take(span).Sum();
            var merge = settings?.VerticalMerge;
            var pads = settings?.TableCellMargin;
            var borders = settings?.TableCellBorders;
            cells.Add(new WordCell(element, column, left, width > 0 ? width : _room / 4)
            {
                PadLeft = WidthOf(pads?.LeftMargin) ?? WidthOf(pads?.StartMargin) ?? _padLeft,
                PadRight = WidthOf(pads?.RightMargin) ?? WidthOf(pads?.EndMargin) ?? _padRight,
                ContinuesBelow = merge?.Val?.InnerText == "restart",
                ContinuesAbove = merge is not null && merge.Val?.InnerText != "restart",
                Background = settings?.Shading is { } shading ? shading.Fill.ToHex() : _background,
                LineAbove = merge is not null ? null : WordParagraphStyle.ColorOf(borders?.TopBorder
                    ?? (row == _firstRow ? _borders?.TopBorder : (BorderType?)null)),
                LineBelow = merge is not null ? null : WordParagraphStyle.ColorOf(borders?.BottomBorder
                    ?? (row == _lastRow ? _borders?.BottomBorder : (BorderType?)_borders?.InsideHorizontalBorder)),
            });
            column += span;
            left += cells[^1].Width;
        }

        return cells;
    }

    // A row has at most 63 columns in Word.
    private static int CountOf(OpenXmlSimpleType? value, int usual) =>
        (int)Math.Clamp(WordValues.ToPoints(value?.InnerText, 1) ?? usual, usual, 63);

    private static double PartOf(string value) => Math.Min(
        1, value.EndsWith('%') ? (WordValues.ToPoints(value[..^1], 100) ?? 1) : WordValues.ToPoints(value, 5000) ?? 1);

    private static double? WidthOf(TableWidthType? width) => width?.Width.ToPoints();
}

/// <param name="Column">The number of the cell's first column.</param>
/// <param name="Left">How far it is from the left of the table.</param>
internal record WordCell(TableCell Element, int Column, double Left, double Width)
{
    public double PadLeft { get; init; }

    public double PadRight { get; init; }

    /// <summary>Whether it is joined with the cell in the row above.</summary>
    public bool ContinuesAbove { get; init; }

    public bool ContinuesBelow { get; init; }

    public string? Background { get; init; }

    /// <summary>The color of the line above the cell, if there is one.</summary>
    public string? LineAbove { get; init; }

    public string? LineBelow { get; init; }
}

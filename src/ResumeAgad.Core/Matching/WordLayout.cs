using System.Globalization;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>
/// Places the text of a Word file on pages. The file only says what comes after what, so the positions are close to what Word
/// shows but not the same. Footers and pictures of text are left out.
/// </summary>
internal class WordLayout
{
    // Tables and text boxes can be inside each other. No resume needs more than a few levels.
    private const int DeepestLevel = 8;

    // Text does not go beside a drawing when there is less room than this.
    private const double NarrowestRoom = 72;

    private readonly MainDocumentPart _document;
    private readonly WordStyles _styles;
    private readonly List<WordPage> _pages = [];
    private int _lastFrame;
    private bool _isFirstPageOfSection;

    private WordLayout(MainDocumentPart document)
    {
        _document = document;
        _styles = new WordStyles(document);
    }

    // One more page is started than is kept, to know whether there is one.
    private bool IsFull => _pages.Count > ExampleFile.MostPages;

    public static Example Create(MainDocumentPart document)
    {
        var layout = new WordLayout(document);
        layout.PlaceSections();
        return new Example(
            [.. layout._pages.Take(ExampleFile.MostPages).Select(page => page.Read())], layout.IsFull);
    }

    private void PlaceSections()
    {
        var body = _document.Document?.Body;
        List<OpenXmlElement> blocks = [];
        WordSection? section = null;
        foreach (var block in body is null ? [] : BlocksIn(body))
        {
            blocks.Add(block);
            if ((block as Paragraph)?.ParagraphProperties?.SectionProperties is not { } end)
                continue;

            section = WordSection.From(end, section);
            PlaceSection(section, blocks);
            blocks = [];
        }

        PlaceSection(WordSection.From(body?.Elements<SectionProperties>().LastOrDefault(), section), blocks);
    }

    private void PlaceSection(WordSection section, List<OpenXmlElement> blocks)
    {
        if (IsFull)
            return;

        _isFirstPageOfSection = true;
        double? columnTop = null;
        if (_pages.Count == 0 || section.StartsOnNewPage)
            AddPage(section);
        else
            columnTop = Math.Max(_pages[^1].Top, _pages[^1].LowestText);

        var (left, width) = section.Columns[0];
        PlaceBlocks(blocks, _styles.Defaults, new WordSpot
        {
            Section = section,
            Page = _pages.Count - 1,
            Left = left,
            Width = width,
            Y = columnTop ?? _pages[^1].Top,
            ColumnTop = columnTop,
            Frame = ++_lastFrame,
        });
    }

    private void AddPage(WordSection section)
    {
        var page = new WordPage(section.Width, section.Height);
        _pages.Add(page);

        var kind = _isFirstPageOfSection && section.HasOwnFirstHeader ? "first" : "default";
        _isFirstPageOfSection = false;
        page.Top = section.MarginTop;
        if (section.Headers.TryGetValue(kind, out var id) && _document.TryGetPartById(id, out var part)
            && part is HeaderPart { Header: { } header })
        {
            var spot = new WordSpot
            {
                Section = section,
                Page = _pages.Count - 1,
                Left = section.MarginLeft,
                Width = section.Width - section.MarginLeft - section.MarginRight,
                Y = section.HeaderTop,
                CanMove = false,
                Frame = ++_lastFrame,
            };
            PlaceBlocks([.. BlocksIn(header)], _styles.Defaults, spot);

            // A tall header moves the text down.
            page.Top = Math.Max(page.Top, spot.Y);
        }
    }

    private void MoveToNextColumn(WordSpot spot, bool toNextPage = false)
    {
        var column = toNextPage || spot.Column + 1 >= spot.Section.Columns.Count ? 0 : spot.Column + 1;
        if (column == 0)
        {
            spot.Page++;
            spot.ColumnTop = null;
            if (spot.Page == _pages.Count)
                AddPage(spot.Section);
        }

        var (before, after) = (spot.Section.Columns[spot.Column], spot.Section.Columns[column]);
        spot.Left += after.Left - before.Left;
        spot.Width = Math.Max(spot.Width + after.Width - before.Width, 1);
        spot.Column = column;
        spot.Y = spot.ColumnTop ?? _pages[spot.Page].Top;
        spot.SpaceAfter = 0;
        spot.Frame = ++_lastFrame;
    }

    private bool IsAtTop(WordSpot spot) => spot.Y <= (spot.ColumnTop ?? _pages[spot.Page].Top) + 0.01;

    // Paragraphs and tables can be inside other elements, such as the fields of a template.
    private static IEnumerable<OpenXmlElement> BlocksIn(OpenXmlElement holder) =>
        ElementsIn(holder, element => element is Paragraph or Table);

    private static IEnumerable<T> ElementsIn<T>(OpenXmlElement holder) where T : OpenXmlElement =>
        ElementsIn(holder, element => element is T).Cast<T>();

    private static IEnumerable<OpenXmlElement> ElementsIn(OpenXmlElement holder, Func<OpenXmlElement, bool> isWanted) =>
        holder.ChildElements.SelectMany(child => isWanted(child) ? [child]
            : child is SdtElement or SdtContentBlock or SdtContentRow or SdtContentCell or CustomXmlElement
                ? ElementsIn(child, isWanted)
                : []);

    private void PlaceBlocks(IReadOnlyList<OpenXmlElement> blocks, WordLook around, WordSpot spot)
    {
        if (spot.Depth > DeepestLevel)
            return;

        for (var i = 0; i < blocks.Count && !IsFull; i++)
        {
            if (blocks[i] is Table table)
                PlaceTable(table, around, spot);
            else if (blocks[i] is Paragraph paragraph)
                PlaceParagraph(paragraph, around, spot, IsSame(i - 1, paragraph), IsSame(i + 1, paragraph));
        }

        bool IsSame(int index, Paragraph paragraph) => index >= 0 && index < blocks.Count
            && blocks[index] is Paragraph other && _styles.StyleOf(other) == _styles.StyleOf(paragraph);
    }

    private void PlaceParagraph(Paragraph paragraph, WordLook around, WordSpot spot, bool isAfterSame, bool isBeforeSame)
    {
        var look = _styles.LookOf(paragraph, around);
        var style = look.Paragraph;
        if (paragraph.ParagraphProperties?.PageBreakBefore.IsOn() == true && spot.CanMove && !IsAtTop(spot))
            MoveToNextColumn(spot, toNextPage: true);

        var markStyle = look.Text.With(paragraph.ParagraphProperties?.ParagraphMarkRunProperties, _styles.Theme);
        var pieces = ImmutableList.CreateBuilder<WordPiece>();
        ReadPieces(paragraph, look.Text, pieces);

        // Word leaves out a paragraph that is hidden with its end, but an empty one takes a line.
        if (pieces.Count == 0 && markStyle.IsHidden)
            return;

        if (!(style.SkipsSpaceBetweenSame && isAfterSame))
            spot.Y += Math.Max(style.Before - spot.SpaceAfter, 0);
        spot.SpaceAfter = 0;

        // Drawings that are not in a line are placed first, because the lines have to go around them.
        foreach (var drawing in pieces.Select(piece => piece.Drawing).OfType<WordDrawing>().Where(drawing => !drawing.IsInText))
            PlaceDrawing(drawing, spot);
        pieces.RemoveAll(piece => piece.Drawing is { IsInText: false });

        PlaceLines(pieces.ToImmutable(), style, markStyle, spot);
        if (!(style.SkipsSpaceBetweenSame && isBeforeSame))
        {
            spot.Y += style.After;
            spot.SpaceAfter = style.After;
        }
    }

    private void PlaceLines(
        ImmutableList<WordPiece> pieces, WordParagraphStyle style, WordTextStyle markStyle, WordSpot spot)
    {
        var usualHeight = HeightOf(pieces.Count == 0 ? markStyle : pieces[0].Style, style);
        MakeRoom(spot, usualHeight);
        var (startPage, startY, areaIndex) = (spot.Page, spot.Y, _pages[spot.Page].Areas.Count);
        if (style.LineAbove is { } above)
            AddLine(spot, spot.Y, style, above);

        var next = 0;
        do
        {
            var (left, width) = RoomAt(spot, usualHeight);
            var line = WordLine.Fill(pieces, next, style, width);
            var height = line.Pieces.Select(item => item.Piece.Kind == WordPieceKind.Drawing
                    ? item.Piece.Drawing!.Height
                    : HeightOf(item.Piece.Style, style))
                .DefaultIfEmpty(usualHeight).Max();
            if (MakeRoom(spot, height))
                (left, width) = RoomAt(spot, height);

            PlaceLine(line, left, spot, height);
            next = line.Next;
            if (next > 0 && spot.CanMove && pieces[next - 1].Kind is WordPieceKind.PageBreak or WordPieceKind.ColumnBreak)
                MoveToNextColumn(spot, toNextPage: pieces[next - 1].Kind == WordPieceKind.PageBreak);
        }
        while (next < pieces.Count && !IsFull);

        if (style.LineBelow is { } below)
            AddLine(spot, spot.Y + 1, style, below);
        if (style.Background is { } color && spot.Page == startPage && spot.Y > startY)
        {
            _pages[spot.Page].Areas.Insert(areaIndex, new PageArea(
                [new PageBox(spot.Left + style.Left, startY, spot.Left + spot.Width - style.Right, spot.Y)], color));
        }
    }

    private static double HeightOf(WordTextStyle text, WordParagraphStyle style) =>
        style.ExactLine ?? Math.Max(text.LineHeight * style.LineSpacing, style.LeastLine ?? 0);

    private void PlaceLine(WordLine line, double left, WordSpot spot, double height)
    {
        var page = _pages[spot.Page];
        var below = line.Pieces.Where(item => item.Piece.Kind == WordPieceKind.Letter)
            .Select(item => item.Piece.Style.Below).DefaultIfEmpty(0).Max();
        var baseline = spot.Y + height - below;
        foreach (var (piece, distance) in line.Pieces)
        {
            var x = left + distance;
            if (piece.Drawing is { } drawing)
            {
                PlaceShapes(drawing, x, baseline - drawing.Height, spot);
                if (drawing.IsFullLine)
                    page.Lines.Add((new PageBox(left, baseline, left + spot.Width, baseline + 1), "#000000"));
            }

            if (piece.Kind != WordPieceKind.Letter)
                continue;

            var style = piece.Style;
            var right = x + piece.Width;
            page.Letters.Add(new PageLetter(
                piece.Text, x, right - style.Spacing, baseline, style.Size, style.Font, style.IsBold,
                style.Color ?? WordPage.ReadableColor)
            {
                Frame = spot.Frame,
            });
            if (style.Background is { } background)
                page.Areas.Add(new PageArea([new PageBox(x, spot.Y, right, spot.Y + height)], background));
            if (style.IsUnderlined)
                page.Lines.Add((new PageBox(x, baseline + 1, right, baseline + 1.5), style.Color ?? "#000000"));
        }

        spot.Y += height;
        page.LowestText = Math.Max(page.LowestText, spot.Y);
    }

    private void AddLine(WordSpot spot, double y, WordParagraphStyle style, string color) => _pages[spot.Page].Lines.Add(
        (new PageBox(spot.Left + style.Left, y, spot.Left + spot.Width - style.Right, y + 0.5), color));

    // Returns whether the line had to go to the next column or page.
    private bool MakeRoom(WordSpot spot, double height)
    {
        if (spot.Y + height <= spot.Bottom || IsAtTop(spot))
            return false;

        MoveToNextColumn(spot);
        return true;
    }

    // Finds the widest place beside the drawings that text goes around, or moves down when there is none.
    private (double Left, double Width) RoomAt(WordSpot spot, double height)
    {
        while (true)
        {
            var (left, right) = (spot.Left, spot.Left + spot.Width);
            var beside = !spot.CanMove ? [] : _pages[spot.Page].Obstacles
                .Where(box => box.Top < spot.Y + height && box.Bottom > spot.Y + 0.01 && box.Left < right && box.Right > left)
                .ToList();
            foreach (var box in beside)
            {
                if (box.Left - left > right - box.Right)
                    right = Math.Min(right, box.Left);
                else
                    left = Math.Max(left, box.Right);
            }

            if (beside.Count == 0 || right - left >= Math.Min(NarrowestRoom, spot.Width))
                return (left, right - left);

            spot.Y = beside.Min(box => box.Bottom);
        }
    }

    private void ReadPieces(OpenXmlElement holder, WordTextStyle style, ImmutableList<WordPiece>.Builder pieces)
    {
        foreach (var child in holder.ChildElements)
        {
            if (child is Run run)
                ReadRun(run, _styles.LookOf(run, style), pieces);
            else if (child is Hyperlink or InsertedRun or MoveToRun or SimpleField or SdtElement or SdtContentRun
                or CustomXmlElement or OpenXmlUnknownElement { LocalName: "smartTag" })
                ReadPieces(child, style, pieces);
        }
    }

    private void ReadRun(OpenXmlElement holder, WordTextStyle style, ImmutableList<WordPiece>.Builder pieces)
    {
        foreach (var child in holder.ChildElements)
        {
            switch (child)
            {
                case AlternateContent versions:
                    // The same thing for new and for older versions of Word.
                    if (versions.ChildElements.FirstOrDefault(
                        version => version is AlternateContentChoice or AlternateContentFallback) is { } newest)
                        ReadRun(newest, style, pieces);
                    break;
                case Drawing drawing when WordDrawings.From(drawing, _styles.Theme) is { } read:
                    pieces.Add(new WordPiece(WordPieceKind.Drawing, style, Drawing: read));
                    break;
                case Picture picture when WordDrawings.From(picture) is { } read:
                    pieces.Add(new WordPiece(WordPieceKind.Drawing, style, Drawing: read));
                    break;
                case Break { Type.InnerText: "page" }:
                    pieces.Add(new WordPiece(WordPieceKind.PageBreak, style));
                    break;
                case Break { Type.InnerText: "column" }:
                    pieces.Add(new WordPiece(WordPieceKind.ColumnBreak, style));
                    break;
                case Break or CarriageReturn:
                    pieces.Add(new WordPiece(WordPieceKind.LineBreak, style));
                    break;
                case var _ when style.IsHidden:
                    break;
                case Text text:
                    AddLetters(text.Text);
                    break;
                case NoBreakHyphen:
                    AddLetters("-");
                    break;
                case SymbolChar { Char.InnerText: { } code } when int.TryParse(
                    code, NumberStyles.HexNumber, null, out var number) && Rune.IsValid(number):
                    AddLetters(new Rune(number).ToString());
                    break;
                case TabChar:
                    pieces.Add(new WordPiece(WordPieceKind.Tab, style));
                    break;
                case PositionalTab tab:
                    pieces.Add(new WordPiece(
                        tab.Alignment?.InnerText == "right" ? WordPieceKind.RightTab : WordPieceKind.Tab, style));
                    break;
            }
        }

        void AddLetters(string text)
        {
            foreach (var letter in (style.IsCapitals ? text.ToUpperInvariant() : text).EnumerateRunes())
            {
                // Some programs write a tab as a letter, and Word shows it as a tab.
                pieces.Add(letter.Value == '\t'
                    ? new WordPiece(WordPieceKind.Tab, style)
                    : new WordPiece(WordPieceKind.Letter, style, Rune.IsWhiteSpace(letter) ? " " : letter.ToString()));
            }
        }
    }

    private void PlaceDrawing(WordDrawing drawing, WordSpot spot)
    {
        var (section, page) = (spot.Section, _pages[spot.Page]);
        var (startX, roomX) = drawing.Across.From switch
        {
            "page" or "leftMargin" => (0, section.Width),
            "rightMargin" => (section.Width - section.MarginRight, section.MarginRight),
            "margin" => (section.MarginLeft, section.Width - section.MarginLeft - section.MarginRight),
            _ => (spot.Left, spot.Width),
        };
        var (startY, roomY) = drawing.Down.From switch
        {
            "page" or "topMargin" => (0, section.Height),
            "bottomMargin" => (section.Height - section.MarginBottom, section.MarginBottom),
            "margin" => (section.MarginTop, section.Height - section.MarginTop - section.MarginBottom),
            _ => (spot.Y, 0),
        };
        var x = startX + DistanceIn(roomX, drawing.Width, drawing.Across);
        var y = startY + DistanceIn(roomY, drawing.Height, drawing.Down);
        PlaceShapes(drawing, x, y, spot);

        if (drawing.Wrapping == WordWrapping.Beside)
            page.Obstacles.Add(new PageBox(x, y, x + drawing.Width, y + drawing.Height));
        else if (drawing.Wrapping == WordWrapping.AboveAndBelow)
            page.Obstacles.Add(new PageBox(0, y, section.Width, y + drawing.Height));

        static double DistanceIn(double room, double size, WordPlace place) => place.Align switch
        {
            "center" => (room - size) / 2,
            "right" or "bottom" or "outside" => room - size,
            "left" or "top" or "inside" => 0,
            _ => place.Distance,
        };
    }

    private void PlaceShapes(WordDrawing drawing, double x, double y, WordSpot spot)
    {
        var page = _pages[spot.Page];
        foreach (var shape in drawing.Shapes)
        {
            var box = new PageBox(x + shape.Box.Left, y + shape.Box.Top, x + shape.Box.Right, y + shape.Box.Bottom);
            if (box.Height <= PageDrawings.ThickestLine)
            {
                if ((shape.Line ?? shape.Fill) is { } lineColor)
                    page.Lines.Add((box, lineColor));
            }
            else if (shape.Fill is { } color)
            {
                page.Areas.Add(new PageArea([box], color));
            }

            if (shape.Content is not null)
            {
                PlaceBlocks([.. BlocksIn(shape.Content)], _styles.Defaults, new WordSpot
                {
                    Section = spot.Section,
                    Page = spot.Page,
                    Left = box.Left + shape.PadLeft,
                    Width = Math.Max(box.Width - 2 * shape.PadLeft, 1),
                    Y = box.Top + shape.PadTop,
                    CanMove = false,
                    Depth = spot.Depth + 1,
                    Frame = ++_lastFrame,
                });
            }
        }
    }

    private void PlaceTable(Table table, WordLook around, WordSpot spot)
    {
        var settings = table.GetFirstChild<TableProperties>();
        var grid = new WordTable(table, settings, _styles, spot.Width);
        var look = _styles.WithStyle(around, settings?.TableStyle?.Val?.Value);
        var left = settings?.TableJustification?.Val?.InnerText switch
        {
            "center" => (spot.Width - grid.Width) / 2,
            "right" or "end" => spot.Width - grid.Width,
            _ => settings?.TableIndentation?.Width.ToPoints() ?? 0,
        };

        // Cells that continue in the rows below, by the number of their first column, with where their text ended.
        Dictionary<int, WordSpot> tall = [];
        var rows = ElementsIn<TableRow>(table).ToList();
        for (var index = 0; index < rows.Count && !IsFull; index++)
        {
            var cells = grid.CellsIn(rows[index], ElementsIn<TableCell>(rows[index]));
            var stillTall = cells.Where(cell => cell.ContinuesAbove).Select(cell => cell.Column);
            foreach (var column in tall.Keys.Except(stillTall).ToList())
            {
                if (tall.Remove(column, out var ended) && spot.IsBefore(ended))
                    spot.MoveTo(ended);
            }

            var start = spot.InCell(spot.Left, spot.Width, spot.Frame);
            var areaIndex = _pages[start.Page].Areas.Count;
            foreach (var cell in cells)
            {
                var inside = start.InCell(
                    start.Left + left + cell.Left + cell.PadLeft,
                    Math.Max(cell.Width - cell.PadLeft - cell.PadRight, 1),
                    ++_lastFrame);
                PlaceBlocks([.. BlocksIn(cell.Element)], look, inside);
                if (cell.ContinuesBelow)
                    tall[cell.Column] = inside;
                else if (!cell.ContinuesAbove && spot.IsBefore(inside))
                    spot.MoveTo(inside);
            }

            var height = rows[index].TableRowProperties?.GetFirstChild<TableRowHeight>()?.Val.ToPoints() ?? 0;
            if (spot.Page == start.Page && spot.Column == start.Column)
                spot.Y = Math.Max(spot.Y, start.Y + Math.Min(height, spot.Section.Height));

            foreach (var cell in cells)
            {
                var cellLeft = start.Left + left + cell.Left;
                var cellRight = cellLeft + cell.Width;
                var bottom = spot.Page == start.Page && spot.Column == start.Column ? spot.Y : start.Bottom;
                if (cell.Background is { } color && bottom < double.PositiveInfinity)
                {
                    _pages[start.Page].Areas.Insert(
                        areaIndex, new PageArea([new PageBox(cellLeft, start.Y, cellRight, bottom)], color));
                }

                if (cell.LineAbove is { } above)
                    _pages[start.Page].Lines.Add((new PageBox(cellLeft, start.Y, cellRight, start.Y + 0.5), above));
                if (cell.LineBelow is { } below)
                    _pages[spot.Page].Lines.Add((new PageBox(cellLeft, spot.Y, cellRight, spot.Y + 0.5), below));
            }

            _pages[spot.Page].LowestText = Math.Max(_pages[spot.Page].LowestText, spot.Y);
        }

        foreach (var ended in tall.Values.Where(spot.IsBefore))
            spot.MoveTo(ended);
    }
}

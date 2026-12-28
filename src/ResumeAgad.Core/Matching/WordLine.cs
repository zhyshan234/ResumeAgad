namespace ResumeAgad.Core.Matching;

internal enum WordPieceKind
{
    Letter,
    Tab,
    RightTab,
    Drawing,
    LineBreak,
    ColumnBreak,
    PageBreak,
}

/// <summary>A letter, or something else that takes a place in a line.</summary>
internal record WordPiece(WordPieceKind Kind, WordTextStyle Style, string Text = "", WordDrawing? Drawing = null)
{
    public double Width { get; } = Kind switch
    {
        WordPieceKind.Letter => Style.WidthOf(Text),
        WordPieceKind.Drawing => Drawing!.IsFullLine ? 0 : Drawing.Width,
        _ => 0,
    };

    public bool IsBreak => Kind is WordPieceKind.LineBreak or WordPieceKind.ColumnBreak or WordPieceKind.PageBreak;

    public bool IsSpace => Kind == WordPieceKind.Letter && string.IsNullOrWhiteSpace(Text);

    public bool CanEndLine => IsSpace || Text is "-" or "–" or "—" || Kind != WordPieceKind.Letter;
}

/// <summary>One line of a paragraph, with how far each piece is from the left.</summary>
/// <param name="Next">The number of the first piece after this line.</param>
internal record WordLine(ImmutableList<(WordPiece Piece, double X)> Pieces, int Next)
{
    // Word has a tab stop at every half inch when a paragraph does not set its own.
    private const double UsualTab = 36;

    /// <summary>Takes as many pieces as fit in the width.</summary>
    /// <param name="first">The number of the first piece of this line.</param>
    public static WordLine Fill(ImmutableList<WordPiece> pieces, int first, WordParagraphStyle style, double width)
    {
        var start = style.Left + (first == 0 ? style.FirstLine : 0);
        var limit = Math.Max(width - style.Right, start + 1);
        var line = new List<(WordPiece Piece, double X)>();
        var x = start;

        if (first == 0 && style.HasBullet)
        {
            // Every kind of bullet becomes this one. The text after it starts where the other lines do.
            var text = pieces.Count > 0 ? pieces[0].Style : new WordTextStyle(10, "");
            var textStart = style.FirstLine < 0 ? style.Left : start + text.Size * 1.5;
            line.Add((new WordPiece(WordPieceKind.Letter, text, "•"), Math.Max(start, textStart - text.Size * 2)));
            x = textStart;
        }

        var next = first;
        var lastEnd = -1;
        while (next < pieces.Count)
        {
            var piece = pieces[next];
            if (piece.IsBreak)
            {
                next++;
                break;
            }

            if (piece.Kind is WordPieceKind.Tab or WordPieceKind.RightTab)
            {
                (x, var stop) = AfterTab(pieces, next, x, style, limit);

                // Text can go up to a tab stop that is outside the margin.
                limit = Math.Max(limit, stop);
            }
            else if (!piece.IsSpace && x + piece.Width > limit + 0.5 && next > first)
            {
                // The word goes to the next line, unless it is the only one here.
                if (lastEnd >= 0)
                {
                    line.RemoveRange(line.Count - (next - lastEnd - 1), next - lastEnd - 1);
                    next = lastEnd + 1;
                }

                break;
            }

            if (piece.CanEndLine)
                lastEnd = next;
            line.Add((piece, x));
            x += piece.Width;
            next++;
        }

        var end = line.LastOrDefault(item => !item.Piece.IsSpace) is { Piece: not null } last ? last.X + last.Piece.Width : start;
        var shift = style.Alignment switch
        {
            "center" => (limit - end) / 2,
            "right" or "end" => limit - end,
            _ => 0,
        };
        return new WordLine([.. line.Select(item => (item.Piece, item.X + Math.Max(shift, 0)))], next);
    }

    private static (double X, double Stop) AfterTab(
        ImmutableList<WordPiece> pieces, int tab, double x, WordParagraphStyle style, double limit)
    {
        var (stop, kind) = pieces[tab].Kind == WordPieceKind.RightTab
            ? (limit, "right")
            : style.Tabs.Where(item => item.Key > x + 0.5).Select(item => (item.Key, item.Value))
                .FirstOrDefault((-1, ""));
        if (stop < 0)
        {
            // The place where the other lines start is a tab stop too.
            stop = x < style.Left - 0.5 ? style.Left : (Math.Floor(x / UsualTab + 0.01) + 1) * UsualTab;
            return (stop, 0);
        }

        var after = pieces.Skip(tab + 1)
            .TakeWhile(piece => !piece.IsBreak && piece.Kind is not (WordPieceKind.Tab or WordPieceKind.RightTab))
            .Sum(piece => piece.Width);
        return (Math.Max(x, stop - kind switch
        {
            "right" or "end" or "decimal" => after,
            "center" => after / 2,
            _ => 0,
        }), stop);
    }
}

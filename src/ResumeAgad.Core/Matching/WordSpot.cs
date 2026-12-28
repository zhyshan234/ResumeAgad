namespace ResumeAgad.Core.Matching;

/// <summary>Where the next line of a Word file goes: in the page's text, or in a table cell, text box or header.</summary>
internal class WordSpot
{
    public required WordSection Section { get; init; }

    public required int Page { get; set; }

    public int Column { get; set; }

    public required double Left { get; set; }

    public required double Width { get; set; }

    public required double Y { get; set; }

    /// <summary>The space below the last paragraph. Only the larger one of this and the space above the next one is used.</summary>
    public double SpaceAfter { get; set; }

    /// <summary>Where the columns start on the section's first page. It is null on the pages after that.</summary>
    public double? ColumnTop { get; set; }

    /// <summary>Whether text that does not fit goes on to the next column or page. In a text box or header it does not.</summary>
    public bool CanMove { get; init; } = true;

    /// <summary>How many tables and text boxes this is inside of.</summary>
    public int Depth { get; init; }

    /// <summary>A number that only this cell, text box or column has.</summary>
    public required int Frame { get; set; }

    public double Bottom => CanMove ? Section.Height - Section.MarginBottom : double.PositiveInfinity;

    public bool IsBefore(WordSpot other) => (Page, Column, Y).CompareTo((other.Page, other.Column, other.Y)) < 0;

    /// <summary>A spot at the same height in a cell of a table.</summary>
    public WordSpot InCell(double left, double width, int frame) => new()
    {
        Section = Section,
        Page = Page,
        Column = Column,
        Left = left,
        Width = width,
        Y = Y,
        ColumnTop = ColumnTop,
        CanMove = CanMove,
        Depth = Depth + 1,
        Frame = frame,
    };

    /// <summary>Goes to where the longest cell of a table row ended.</summary>
    public void MoveTo(WordSpot other)
    {
        Left += Section.Columns[other.Column].Left - Section.Columns[Column].Left;
        (Page, Column, Y, ColumnTop, SpaceAfter) = (other.Page, other.Column, other.Y, other.ColumnTop, 0);
    }
}

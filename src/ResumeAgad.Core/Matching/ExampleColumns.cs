namespace ResumeAgad.Core.Matching;

/// <summary>
/// Whether an example has two columns, and where the right one starts. Parts of the page can still go across both, such as a summary
/// above them.
/// </summary>
internal class ExampleColumns
{
    // Two short sections side by side at the end of a page take up less of it than this.
    private const double LeastPart = 0.15;

    private readonly ImmutableList<PageText> _texts;
    private readonly double _rightStart = double.PositiveInfinity;
    private readonly bool _isRightMain;

    private ExampleColumns(ImmutableList<PageText> texts) => _texts = texts;

    private ExampleColumns(ImmutableList<PageText> texts, double rightStart) : this(texts)
    {
        _rightStart = rightStart;
        _isRightMain = LettersOn(isRight: true) > LettersOn(isRight: false);

        int LettersOn(bool isRight) => LettersIn(texts.Where(text => IsRight(text) == isRight && !IsAcross(text)));
    }

    /// <summary>Whether the right column has more text than the left one.</summary>
    public bool IsRightMain => _isRightMain;

    /// <summary>Where the right column starts. Only two columns have this.</summary>
    public double RightStart => _rightStart;

    public bool AreTwo => _rightStart < double.PositiveInfinity;

    /// <summary>Whether the two columns take up a good part of the height of the text.</summary>
    /// <param name="headings">All headings, from top to bottom.</param>
    public bool FillMuchOfPage(ImmutableList<Heading> headings)
    {
        if (!AreTwo)
            return false;

        var inColumns = headings.FindAll(heading => !IsAcross(heading, headings))
            .SelectMany(heading => TextsUnder(heading, headings).Prepend(heading.First));
        return HeightOf(inColumns) >= HeightOf(_texts) * LeastPart;

        static double HeightOf(IEnumerable<PageText> texts) => texts.GroupBy(text => text.Page)
            .Sum(page => page.Max(text => text.Text.Y) - page.Min(text => text.Text.Y));
    }

    /// <param name="headings">The headings with known words, from top to bottom.</param>
    public static ExampleColumns Find(ImmutableList<PageText> texts, ImmutableList<Heading> headings)
    {
        var one = new ExampleColumns(texts);
        if (headings.Count < 2 || AreCentered(headings))
            return one;

        // The headings of each column start at about the same place, so there is a wide gap between the two places.
        var starts = headings.Select(heading => heading.First.Text.X).Order().ToList();
        var (gap, right) = starts.Zip(starts.Skip(1), (left, next) => (next - left, next)).Max();
        if (gap < headings[0].First.PageWidth * 0.15)
            return one;

        var two = new ExampleColumns(texts, StartOfRight(texts, headings, right) - 5);
        return two.AreBeside(headings) ? two : one;
    }

    // Centered headings start further right than their column. The longer texts below the first of them show where it starts. Above
    // it, the contact details can go across the page.
    private static double StartOfRight(ImmutableList<PageText> texts, ImmutableList<Heading> headings, double firstHeading)
    {
        var onRight = headings.FindAll(heading => heading.First.Text.X >= firstHeading);
        var leftEnds = headings.Except(onRight).Max(heading => heading.First.Text.Right);
        return texts.Where(text => text.Place.CompareTo(onRight[0].First.Place) >= 0).Select(text => text.Text)
            .Where(text => text.X > leftEnds && onRight.Exists(
                heading => text.X < heading.First.Text.Right && text.Right > heading.First.Text.X))
            .Select(text => text.X).Append(firstHeading).Min();
    }

    public bool IsRight(PageText text) => text.Text.X >= _rightStart;

    /// <summary>Whether a text is in the column with less text.</summary>
    public bool IsSide(PageText text) => AreTwo && IsRight(text) != _isRightMain;

    public bool IsAloneInRow(PageText text) =>
        text.Row.Texts.All(other => other == text.Text || (other.X >= _rightStart) != IsRight(text));

    /// <summary>Puts the headings in reading order. Between parts that go across the page, the main column comes first.</summary>
    /// <param name="headings">All headings, from top to bottom.</param>
    public ImmutableList<Heading> Order(ImmutableList<Heading> headings)
    {
        if (!AreTwo)
            return headings;

        // Each heading that goes across the page starts a new part, and is the first one in it.
        var across = headings.FindAll(heading => IsAcross(heading, headings));
        return
        [
            .. headings
                .OrderBy(heading => across.Count(start => start.First.Place.CompareTo(heading.First.Place) <= 0))
                .ThenBy(heading => !across.Contains(heading) && IsSide(heading.First)),
        ];
    }

    /// <summary>The texts from a heading, without its own, to the next one in the same column.</summary>
    public IEnumerable<PageText> TextsUnder(Heading heading, ImmutableList<Heading> headings)
    {
        var isRight = IsRight(heading.First);
        var end = headings.Where(other => IsRight(other.First) == isRight && IsAfter(other.First, heading.Last))
            .Select(other => (PageText?)other.First).FirstOrDefault();

        // Some examples have headings on the left with the text beside them.
        return _texts.Where(text => text != heading.First && text != heading.Last && IsRight(text) == isRight
            && (IsAfter(text, heading.Last) || text.Row == heading.Last.Row) && (end is null || IsAfter(end, text)));

        static bool IsAfter(PageText text, PageText other) => text.Place.CompareTo(other.Place) > 0;
    }

    private static int LettersIn(IEnumerable<PageText> texts) => texts.Sum(text => text.Text.Text.Length);

    private bool IsAcross(PageText text) => !IsRight(text) && text.Text.Right > _rightStart + text.Text.Size;

    private bool IsAcross(Heading heading, ImmutableList<Heading> headings) => TextsUnder(heading, headings).Prepend(heading.First)
        .Any(text => text.Page == heading.First.Page && IsAcross(text));

    // An indented heading below the others does not make a column. Both sides need text at the same height.
    private bool AreBeside(ImmutableList<Heading> headings)
    {
        var inColumns = headings.RemoveAll(heading => IsAcross(heading, headings));
        return HasTextBeside(isRight: true) && HasTextBeside(isRight: false);

        bool HasTextBeside(bool isRight) =>
            inColumns.Find(heading => IsRight(heading.First) == isRight) is { } first
            && _texts.Exists(text => IsRight(text) != isRight && !IsAcross(text)
                && text.Page == first.First.Page && text.Text.Y > first.First.Text.Y - first.Style.Size);
    }

    /// <summary>Whether the headings have the same middle, or all end on the right.</summary>
    private static bool AreCentered(ImmutableList<Heading> headings)
    {
        return AreEven(text => (text.X + text.Right) / 2) || AreEven(text => text.Right);

        bool AreEven(Func<ExampleText, double> placeOf) =>
            headings.Max(heading => placeOf(heading.First.Text)) - headings.Min(heading => placeOf(heading.First.Text)) < 12;
    }
}

namespace ResumeAgad.Core.Matching;

/// <summary>
/// Finds the headings of an example. The ones with words that are known show which style headings have, and that style then finds
/// the ones with other words.
/// </summary>
internal class HeadingFinder
{
    private const int LongestTitle = 48;
    private const int MostUnusualWords = 5;

    private readonly ImmutableList<PageText> _texts;
    private readonly double _textSize;
    private readonly string _textColor;
    private readonly ImmutableList<Heading> _candidates;

    public HeadingFinder(ImmutableList<PageText> texts, double textSize)
    {
        _texts = texts;
        _textSize = textSize;
        _textColor = PageText.MostCommon(texts, text => text.Color);
        _candidates = JoinLines(texts.Where(CanBeHeading).Select(Heading.From));
    }

    /// <summary>The headings with words that are known, from top to bottom.</summary>
    public ImmutableList<Heading> FindKnown()
    {
        var known = _candidates.RemoveAll(heading => heading.Topic is null);
        var main = known.GroupBy(heading => heading.Style)
            .OrderByDescending(CountTopics).ThenByDescending(group => group.Key.Size)
            .FirstOrDefault()?.Key;
        return main is null ? [] : known.RemoveAll(heading => heading.Style != main && !IsLike(heading.Style, main));
    }

    /// <summary>Adds the headings with other words that share a style with at least two known topics.</summary>
    public ImmutableList<Heading> AddUnusual(ImmutableList<Heading> known, ExampleColumns columns)
    {
        if (known.IsEmpty)
            return [];

        var styles = known.GroupBy(heading => heading.Style).Where(group => CountTopics(group) > 1)
            .Select(group => group.Key).ToHashSet();

        // A text beside a heading is often a date, which makes it a job. Some examples have all headings beside their sections.
        var haveTextBeside = known.Count(heading => !columns.IsAloneInRow(heading.First)) > known.Count / 2;

        // What comes before the first known heading is the person's name and headline.
        var unusual = _candidates.Where(heading => heading.Topic is null && styles.Contains(heading.Style)
            && heading.First.Place.CompareTo(known[0].First.Place) > 0
            && !heading.First.HasDate && !heading.Title.Any(character => char.IsDigit(character) || character == '@')
            && heading.Title.Any(char.IsLetter) && heading.Title.Split(' ').Length <= MostUnusualWords
            && (haveTextBeside || columns.IsAloneInRow(heading.First)));

        var headings = known.Concat(unusual).OrderBy(heading => heading.First.Place).ToImmutableList();
        var names = new[] { false, true }.SelectMany(isRight => FindNames(
            [.. headings.Where(heading => columns.IsRight(heading.First) == isRight)],
            [.. _texts.Where(text => columns.IsRight(text) == isRight)])).ToHashSet();
        return headings.RemoveAll(names.Contains);
    }

    // When the text right under a heading has the same style, it is the name of a job or school. So are others with that style, up
    // to the next known heading.
    private static IEnumerable<Heading> FindNames(ImmutableList<Heading> headings, ImmutableList<PageText> texts)
    {
        var areNames = false;
        foreach (var heading in headings)
        {
            if (heading.Topic is null)
            {
                if (areNames)
                    yield return heading;
                continue;
            }

            var next = texts.ElementAtOrDefault(texts.IndexOf(heading.Last) + 1);
            areNames = next is not null && HeadingStyle.Of(next.Text) == heading.Style
                && !headings.Exists(other => other.First == next && other.Topic is not null);
        }
    }

    private bool CanBeHeading(PageText text)
    {
        var style = HeadingStyle.Of(text.Text);

        // A text in the middle of a row, such as a place or a date, belongs to the text before it. In a column it can be a heading.
        return (text.Row.Texts[0] == text.Text || text.Text.X > text.PageWidth / 4)
            && text.Text.Text.Length < LongestTitle
            && text.Text.Text[^1] is not ('.' or ',' or ';')
            && (!text.Text.HasBullet || style.IsClear(_textSize))
            && (style.IsClear(_textSize) || style.IsBold || text.Text.Color != _textColor);
    }

    // People forget to format a heading, and columns can have headings of different sizes. Labels inside a section, such as Languages
    // among the skills, are only bold or are smaller.
    private bool IsLike(HeadingStyle style, HeadingStyle main) =>
        style.IsCapitals == main.IsCapitals && style.IsClear(_textSize)
        && (style.IsLarger(_textSize) || style.Size >= main.Size * 0.95);

    private static int CountTopics(IEnumerable<Heading> headings) => headings.Select(heading => heading.Topic).Distinct().Count();

    private static ImmutableList<Heading> JoinLines(IEnumerable<Heading> lines)
    {
        List<Heading> joined = [];
        foreach (var line in lines)
        {
            // Texts of another column can be between the two lines.
            var index = joined.FindLastIndex(heading => heading.JoinWith(line) is not null);
            if (index >= 0)
                joined[index] = joined[index].JoinWith(line)!;
            else
                joined.Add(line);
        }

        return [.. joined];
    }
}

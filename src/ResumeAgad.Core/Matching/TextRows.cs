namespace ResumeAgad.Core.Matching;

/// <summary>
/// Joins the letters of a page into rows of text. A PDF only says where each letter goes, not which ones make a word or a line.
/// Letters of a Word file come here too, so that both kinds of files give the same result.
/// All limits are parts of the text size.
/// </summary>
internal static class TextRows
{
    private const double RowDrift = 0.35;
    private const double WideGap = 1.2;
    private const double SpaceGap = 0.15;
    private const double BulletGap = 3;

    // Letters drawn twice this close together are one letter made to look bold.
    private const double SameLetterGap = 0.1;

    // The last two are bullets in the Symbol and Wingdings fonts.
    private const string Bullets = "•●▪◦‣■○·∙–-\uF0B7\uF0A7";

    public static IEnumerable<ImmutableList<ExampleText>> From(IEnumerable<PageLetter> letters) =>
        Rows(letters.Where(letter => letter.Text != "" && letter.Size > 0))
            .Select(row => row.GroupBy(letter => letter.Frame)
                .SelectMany(frame => TakeOutBullets([.. Split(RemoveDoubles(frame)).Select(Join)]))
                .OrderBy(text => text.X)
                .ToImmutableList())
            .Where(row => !row.IsEmpty);

    private static IEnumerable<List<PageLetter>> Rows(IEnumerable<PageLetter> letters)
    {
        List<PageLetter> row = [];
        foreach (var letter in letters.OrderBy(letter => letter.Y))
        {
            if (row.Count > 0 && letter.Y - row[0].Y >= Math.Min(row[0].Size, letter.Size) * RowDrift)
            {
                yield return row;
                row = [];
            }

            row.Add(letter);
        }

        if (row.Count > 0)
            yield return row;
    }

    private static List<PageLetter> RemoveDoubles(IEnumerable<PageLetter> row)
    {
        List<PageLetter> single = [];
        foreach (var letter in row.OrderBy(letter => letter.X))
        {
            if (single.Count > 0 && single[^1] is var last && last.Text == letter.Text
                && letter.X - last.X < letter.Size * SameLetterGap)
                single[^1] = last with { IsBold = true };
            else
                single.Add(letter);
        }

        return single;
    }

    // Starts a new text after each wide gap, and after a bullet.
    private static IEnumerable<List<PageLetter>> Split(List<PageLetter> row)
    {
        List<PageLetter> text = [];
        PageLetter? last = null;
        foreach (var letter in row)
        {
            // Spaces only matter inside a text, because a row can use many of them to push a date to the right.
            if (letter.IsSpace)
            {
                if (text.Count > 0)
                    text.Add(letter);
                continue;
            }

            if (last is not null
                && (letter.X - last.Right >= Math.Max(last.Size, letter.Size) * WideGap
                    || IsBullet(string.Concat(text.Select(part => part.Text)).Trim())))
            {
                yield return text;
                text = [];
            }

            text.Add(letter);
            last = letter;
        }

        if (text.Count > 0)
            yield return text;
    }

    private static ExampleText Join(List<PageLetter> letters)
    {
        var visible = letters.Where(letter => !letter.IsSpace).ToList();
        var size = visible.Max(letter => letter.Size);
        var spaceGap = LetterSpacing(letters) + size * SpaceGap;

        var text = "";
        PageLetter? last = null;
        foreach (var letter in letters)
        {
            if (letter.IsSpace || (last is { IsSpace: false } && letter.X - last.Right > spaceGap))
                text += " ";
            if (!letter.IsSpace)
                text += letter.Text;
            last = letter;
        }

        var x = visible[0].X;
        return new ExampleText(
            string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
            x,
            visible[0].Y,
            visible[^1].Right - x,
            size,
            MostCommon(visible, letter => letter.Font),
            visible.All(letter => letter.IsBold),
            MostCommon(visible, letter => letter.Color));
    }

    // Headings often have extra space between all letters, which must not be read as spaces between words.
    private static double LetterSpacing(List<PageLetter> letters)
    {
        var gaps = letters.Zip(letters.Skip(1))
            .Where(pair => !pair.First.IsSpace && !pair.Second.IsSpace)
            .Select(pair => pair.Second.X - pair.First.Right)
            .Order()
            .ToList();
        return gaps.Count < 3 ? 0 : Math.Max(0, gaps[gaps.Count / 2]);
    }

    private static string MostCommon(List<PageLetter> letters, Func<PageLetter, string> part) =>
        letters.CountBy(part).MaxBy(count => count.Value).Key;

    private static bool IsBullet(string text) => text.Length == 1 && Bullets.Contains(text[0]);

    private static ImmutableList<ExampleText> TakeOutBullets(ImmutableList<ExampleText> row)
    {
        var texts = ImmutableList.CreateBuilder<ExampleText>();
        for (var i = 0; i < row.Count; i++)
        {
            if (i + 1 < row.Count && IsBullet(row[i].Text))
            {
                // A bullet is much closer to the text after it. One in the middle separates two texts, or two dates.
                var before = i == 0 ? double.MaxValue : row[i].X - row[i - 1].Right;
                var after = row[i + 1].X - row[i].Right;
                if (after < before / 2 && after < row[i + 1].Size * BulletGap)
                {
                    texts.Add(row[++i] with { HasBullet = true });
                    continue;
                }
            }

            texts.Add(row[i]);
        }

        return texts.ToImmutable();
    }
}

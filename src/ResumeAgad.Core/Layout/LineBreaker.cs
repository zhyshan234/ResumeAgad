using System.Globalization;

namespace ResumeAgad.Core.Layout;

/// <summary>A stretch of text in one style. Neighboring runs are joined with a space.</summary>
internal record TextRun(string Text, TextStyle Style);

/// <summary>One word, or one piece of a word too long for a line.</summary>
internal class Word(string text, TextStyle style)
{
    public string Text { get; } = text;
    public TextStyle Style { get; } = style;
    public double Width { get; } = ResumeFonts.Measure(text, style);

    /// <summary>The width of a space after this word.</summary>
    public double SpaceWidth { get; } = ResumeFonts.Measure(" ", style);
}

/// <summary>Splits text into lines that fit a width.</summary>
internal static class LineBreaker
{
    public static List<List<Word>> Break(IEnumerable<TextRun> runs, double maxWidth)
    {
        var lines = new List<List<Word>>();
        var end = 0.0;

        foreach (var word in runs.SelectMany(run => WordsIn(run, maxWidth)))
        {
            var start = lines.Count > 0 ? end + lines[^1][^1].SpaceWidth : 0;
            if (lines.Count == 0 || start + word.Width > maxWidth)
            {
                lines.Add([]);
                start = 0;
            }

            lines[^1].Add(word);
            end = start + word.Width;
        }

        return lines;
    }

    public static double WidthOf(IReadOnlyList<Word> line) =>
        line.Sum(word => word.Width) + line.SkipLast(1).Sum(word => word.SpaceWidth);

    private static IEnumerable<Word> WordsIn(TextRun run, double maxWidth) =>
        ResumeFonts.RemoveInvisible(run.Text)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(text => Fit(new Word(text, run.Style), maxWidth));

    // A word wider than the line, such as a long web address, is cut into pieces that fit.
    private static IEnumerable<Word> Fit(Word word, double maxWidth)
    {
        if (word.Width <= maxWidth)
        {
            yield return word;
            yield break;
        }

        var piece = "";
        var characters = StringInfo.GetTextElementEnumerator(word.Text);
        while (characters.MoveNext())
        {
            var character = characters.GetTextElement();
            if (piece != "" && ResumeFonts.Measure(piece + character, word.Style) > maxWidth)
            {
                yield return new Word(piece, word.Style);
                piece = "";
            }

            piece += character;
        }

        yield return new Word(piece, word.Style);
    }
}

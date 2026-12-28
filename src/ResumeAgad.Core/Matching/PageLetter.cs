namespace ResumeAgad.Core.Matching;

/// <summary>One letter on a page. Y is the baseline, measured down from the top of the page.</summary>
internal record PageLetter(
    string Text, double X, double Right, double Y, double Size, string Font, bool IsBold, string Color)
{
    /// <summary>
    /// Which table cell, text box or column of a Word file the letter is in. Letters in different ones never make one text.
    /// A PDF does not say, so all of its letters have the same number.
    /// </summary>
    public int Frame { get; init; }

    public bool IsSpace => string.IsNullOrWhiteSpace(Text);
}

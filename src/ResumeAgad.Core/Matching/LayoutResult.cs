namespace ResumeAgad.Core.Matching;

/// <summary>What came of looking for the sections and look of an example.</summary>
public abstract record LayoutResult
{
    public sealed record Found(ExampleLayout Layout) : LayoutResult;

    /// <param name="Message">What is wrong and what to try, in words to show the user.</param>
    public sealed record NotFound(string Message) : LayoutResult;
}

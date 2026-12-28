namespace ResumeAgad.Core.Matching;

/// <summary>What came of reading the example a user chose.</summary>
public abstract record ExampleResult
{
    public sealed record Read(Example Example) : ExampleResult;

    /// <param name="Message">What is wrong and what to try, in words to show the user.</param>
    public sealed record NotRead(string Message) : ExampleResult;
}

namespace ResumeAgad.Core;

public record Profile
{
    public string Name { get; init; } = "";
    public string Headline { get; init; } = "";
    public string Location { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Email { get; init; } = "";
    public ImmutableList<ProfileLink> Links { get; init; } = [];
}

public record ProfileLink
{
    public required string Id { get; init; }
    public string Label { get; init; } = "";
    public string Url { get; init; } = "";
}

namespace ResumeAgad.Core;

public record Profile
{
    public string Name { get; init; } = "";
    public string Headline { get; init; } = "";
    public string Location { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Email { get; init; } = "";
    public ImmutableList<ProfileLink> Links { get; init; } = [];

    public Profile AddLink(ProfileLink link) => this with { Links = Links.Add(link) };

    public Profile ChangeLink(string id, Func<ProfileLink, ProfileLink> change) =>
        this with { Links = [.. Links.Select(link => link.Id == id ? change(link) : link)] };

    public Profile DeleteLink(string id) => this with { Links = Links.RemoveAll(link => link.Id == id) };
}

public record ProfileLink
{
    public required string Id { get; init; }
    public string Label { get; init; } = "";
    public string Url { get; init; } = "";
}

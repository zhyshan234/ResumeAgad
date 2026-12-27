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

/// <summary>IDs of the details that each resume can show or hide. There is one of each, so their IDs never change.</summary>
public static class ProfileDetail
{
    public const string Headline = "headline";
    public const string Location = "location";
    public const string Phone = "phone";
    public const string Email = "email";
}

public record ProfileLink
{
    public required string Id { get; init; }
    public string Label { get; init; } = "";
    public string Url { get; init; } = "";
}

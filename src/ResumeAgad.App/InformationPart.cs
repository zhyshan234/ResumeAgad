using System.Collections.ObjectModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>One choice in the list of parts, such as Personal or Experience.</summary>
public abstract class InformationPart(string title, int? count)
{
    public string Title { get; } = title;
    public int? Count { get; } = count;

    public static IReadOnlyList<InformationPart> AllIn(EditSession session) =>
        [new PersonalPart(session), .. session.Data.Sections.Select(section => new SectionPart(section))];
}

/// <summary>The person's name, contact details and links, which can be changed.</summary>
public class PersonalPart : InformationPart
{
    private readonly EditSession _session;

    public PersonalPart(EditSession session) : base("Personal", null)
    {
        _session = session;
        var saved = session.Data.Profile;
        Fields =
        [
            new("Full name", saved.Name, text => session.ChangeProfile(profile => profile with { Name = text })),
            new("Usual headline", saved.Headline, text => session.ChangeProfile(profile => profile with { Headline = text })),
            new("Email", saved.Email, text => session.ChangeProfile(profile => profile with { Email = text })),
            new("Phone", saved.Phone, text => session.ChangeProfile(profile => profile with { Phone = text })),
            new("City and country", saved.Location, text => session.ChangeProfile(profile => profile with { Location = text })),
        ];
        Links = [.. saved.Links.Select(FormFor)];
    }

    public IReadOnlyList<TextField> Fields { get; }
    public ObservableCollection<LinkForm> Links { get; }

    public void AddLink()
    {
        var link = new ProfileLink { Id = Guid.NewGuid().ToString() };
        _session.ChangeProfile(profile => profile.AddLink(link));
        Links.Add(FormFor(link));
    }

    public void DeleteLink(LinkForm link)
    {
        _session.ChangeProfile(profile => profile.DeleteLink(link.Id));
        Links.Remove(link);
    }

    private LinkForm FormFor(ProfileLink saved)
    {
        void Change(Func<ProfileLink, ProfileLink> change) =>
            _session.ChangeProfile(profile => profile.ChangeLink(saved.Id, change));

        return new(saved.Id,
        [
            new("Link name", saved.Label, text => Change(link => link with { Label = text })) { IsOnResume = false },
            new("Web address", saved.Url, text => Change(link => link with { Url = text })),
        ]);
    }
}

public record LinkForm(string Id, IReadOnlyList<TextField> Fields);

/// <summary>A section of the resume, such as Experience. It can only be read for now.</summary>
public class SectionPart(Section section)
    : InformationPart(section.Title, section.Kind == SectionKind.Text ? null : section.Entries.Count)
{
    public IReadOnlyList<InformationItem> Items { get; } = section.Kind != SectionKind.Text
        ? [.. section.Entries.Select(From)]
        : section.Text != "" ? [new("Text", section.Text)] : [];

    private static InformationItem From(Entry entry)
    {
        string[] details = [entry.Organization, entry.Tools, entry.Dates, entry.Location, entry.Link, entry.Text];
        string[] lines = [string.Join(", ", details.Where(detail => detail != "")), .. entry.Points.Select(point => "• " + point.Text)];
        return new(entry.Title, string.Join("\n", lines.Where(line => line != "")));
    }
}

public record InformationItem(string Label, string Text);

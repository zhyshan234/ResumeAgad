using System.Collections.ObjectModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>One choice in the list of parts, such as Personal or Experience.</summary>
public abstract class InformationPart(string title)
{
    public string Title { get; } = title;

    /// <summary>The jobs, projects or other entries in this part, or null if it has none to list.</summary>
    public virtual ItemList? Entries => null;

    public static IReadOnlyList<InformationPart> AllIn(EditSession session) =>
        [new PersonalPart(session), .. session.Data.Sections.Select(section => From(session, section))];

    private static InformationPart From(EditSession session, Section section) =>
        section.Kind == SectionKind.Text ? new TextPart(session, section) : new EntriesPart(session, section);
}

/// <summary>The person's name, contact details and links, which can be changed.</summary>
public class PersonalPart : InformationPart
{
    private readonly EditSession _session;

    public PersonalPart(EditSession session) : base("Personal")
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

/// <summary>A section that is one paragraph, such as a summary.</summary>
public class TextPart(EditSession session, Section saved) : InformationPart(saved.Title)
{
    public TextField Field { get; } = new(
        saved.Title, saved.Text, text => session.ChangeSection(saved.Id, section => section with { Text = text }))
    {
        IsLong = true,
        ShowsLabel = false,
    };
}

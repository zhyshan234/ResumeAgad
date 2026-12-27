using System.Collections.ObjectModel;
using System.ComponentModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>One choice in the list of parts, such as Personal or Experience.</summary>
public abstract class InformationPart : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public abstract string Title { get; }

    public virtual bool IsInMenu => true;

    /// <summary>The jobs, projects or other entries in this part, or null if it has none to list.</summary>
    public virtual ItemList? Entries => null;

    protected void Announce(string property) => PropertyChanged?.Invoke(this, new(property));
}

/// <summary>The person's name, contact details and links, which can be changed.</summary>
public class PersonalPart : InformationPart
{
    private readonly EditSession _session;

    public PersonalPart(EditSession session)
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

    public override string Title => "Personal";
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
public class TextPart : SectionPart
{
    public TextPart(EditSession session, Section saved) : base(session, saved) =>
        Field = new(saved.Title, saved.Text, text => Change(section => section with { Text = text }))
        {
            IsLong = true,
            ShowsLabel = false,
        };

    public TextField Field { get; }
}

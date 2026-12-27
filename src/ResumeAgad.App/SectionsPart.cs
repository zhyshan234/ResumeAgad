using System.Collections.ObjectModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user chooses which sections their resumes can use, and adds their own.</summary>
public class SectionsPart : InformationPart
{
    private readonly EditSession _session;
    private readonly PersonalPart _personal;

    public SectionsPart(EditSession session)
    {
        _session = session;
        _personal = new PersonalPart(session);
        var sections = session.Data.Sections.Select(section => SectionPart.From(session, section)).ToList();
        UsualSections = [.. sections.Where(section => !section.IsOwn)];
        OwnSections = [.. sections.Where(section => section.IsOwn)];
        AllParts = [_personal, .. sections, this];
    }

    public override string Title => "Choose sections";

    public IReadOnlyList<SectionPart> UsualSections { get; }
    public ObservableCollection<SectionPart> OwnSections { get; }

    /// <summary>Every part of the user's information in order, including sections that are off.</summary>
    public ObservableCollection<InformationPart> AllParts { get; }

    public void AddSection()
    {
        var section = new Section { Id = Guid.NewGuid().ToString(), Kind = SectionKind.Custom };
        _session.AddSection(section);

        var part = SectionPart.From(_session, section);
        OwnSections.Add(part);
        AllParts.Insert(AllParts.IndexOf(this), part);
    }

    public void DeleteSection(SectionPart section)
    {
        _session.DeleteSection(section.Id);
        OwnSections.Remove(section);
        AllParts.Remove(section);
    }

    /// <summary>Makes every form match the saved information after undo or redo.</summary>
    /// <returns>The part where something changed, or null if nothing did.</returns>
    public InformationPart? Show(SavedData before, SavedData now)
    {
        _personal.Show(now.Profile);
        foreach (var part in UsualSections)
            part.Show(now.Sections.Single(section => section.Id == part.Id));

        OwnSections.Show(
            now.Sections.RemoveAll(section => section.Kind != SectionKind.Custom),
            (part, section) => part.Id == section.Id,
            (part, section) => part.Show(section),
            section => SectionPart.From(_session, section));
        AllParts.Show<InformationPart, InformationPart>(
            [_personal, .. UsualSections, .. OwnSections, this], ReferenceEquals, (_, _) => { }, part => part);

        return FindChange(before, now);
    }

    private InformationPart? FindChange(SavedData before, SavedData now)
    {
        if (before.Profile != now.Profile)
            return _personal;

        // Sections are added, deleted, renamed and turned on or off here. Everything else is changed in the section's own form.
        if (!before.Sections.Select(NameAndUse).SequenceEqual(now.Sections.Select(NameAndUse)))
            return this;

        var changed = now.Sections.Except(before.Sections).FirstOrDefault();
        return AllParts.OfType<SectionPart>().FirstOrDefault(part => part.Id == changed?.Id);
    }

    private static (string, string, bool) NameAndUse(Section section) => (section.Id, section.Title, section.IsOn);
}

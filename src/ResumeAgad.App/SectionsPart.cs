using System.Collections.ObjectModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user chooses which sections their resumes can use, and adds their own.</summary>
public class SectionsPart : InformationPart
{
    private readonly EditSession _session;

    public SectionsPart(EditSession session)
    {
        _session = session;
        var sections = session.Data.Sections.Select(section => SectionPart.From(session, section)).ToList();
        UsualSections = [.. sections.Where(section => !section.IsOwn)];
        OwnSections = [.. sections.Where(section => section.IsOwn)];
        AllParts = [new PersonalPart(session), .. sections, this];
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
}

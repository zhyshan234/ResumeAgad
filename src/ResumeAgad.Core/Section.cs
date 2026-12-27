namespace ResumeAgad.Core;

public enum SectionKind { Text, Experience, Education, Projects, Skills, Certificates, Custom }

public record Section
{
    public required string Id { get; init; }
    public required SectionKind Kind { get; init; }
    public string Title { get; init; } = "";

    /// <summary>Whether resumes can use this section. Turning it off keeps everything in it.</summary>
    public bool IsOn { get; init; } = true;

    /// <summary>The paragraph in a text section, such as a summary.</summary>
    public string Text { get; init; } = "";

    public ImmutableList<Entry> Entries { get; init; } = [];

    public Section AddEntry(Entry entry) => this with { Entries = Entries.Add(entry) };

    public Section ChangeEntry(string id, Func<Entry, Entry> change) =>
        this with { Entries = [.. Entries.Select(entry => entry.Id == id ? change(entry) : entry)] };

    /// <summary>Moves an entry down by a number of places, or up if it is negative. It stops at either end.</summary>
    public Section MoveEntry(string id, int places) =>
        this with { Entries = Entries.Move(Entries.FindIndex(entry => entry.Id == id), places) };

    public Section DeleteEntry(string id) => this with { Entries = Entries.RemoveAll(entry => entry.Id == id) };
}

/// <summary>A job, degree, project, certificate or skill group.</summary>
public record Entry
{
    public required string Id { get; init; }
    public string Title { get; init; } = "";
    public string Organization { get; init; } = "";
    public string Dates { get; init; } = "";
    public string Location { get; init; } = "";
    public string Tools { get; init; } = "";
    public string Link { get; init; } = "";

    /// <summary>The list of skills in a skill group.</summary>
    public string Text { get; init; } = "";

    public ImmutableList<Point> Points { get; init; } = [];

    public Entry AddPoint(Point point) => this with { Points = Points.Add(point) };

    public Entry ChangePoint(string id, Func<Point, Point> change) =>
        this with { Points = [.. Points.Select(point => point.Id == id ? change(point) : point)] };

    /// <summary>Moves a point down by a number of places, or up if it is negative. It stops at either end.</summary>
    public Entry MovePoint(string id, int places) =>
        this with { Points = Points.Move(Points.FindIndex(point => point.Id == id), places) };

    public Entry DeletePoint(string id) => this with { Points = Points.RemoveAll(point => point.Id == id) };
}

public record Point
{
    public required string Id { get; init; }
    public string Text { get; init; } = "";
}

internal static class ListOrder
{
    public static ImmutableList<T> Move<T>(this ImmutableList<T> list, int index, int places) =>
        index < 0 ? list : list.RemoveAt(index).Insert(Math.Clamp(index + places, 0, list.Count - 1), list[index]);

    /// <summary>Puts items in a resume's order. Ones missing from it, such as ones added later, come last in their saved order.</summary>
    public static IEnumerable<T> InOrder<T>(this IEnumerable<T> items, Func<T, string> idOf, ImmutableList<string> order) =>
        items.OrderBy(item => order.IndexOf(idOf(item)) is var index and >= 0 ? index : int.MaxValue);
}

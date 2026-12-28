using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>
/// Works out how text looks in a Word file. Settings come from the file's defaults, then the table's style, the paragraph's
/// style, the text's style and the text itself. Each one changes only a few of them.
/// </summary>
internal class WordStyles
{
    private readonly Dictionary<string, Style> _styles = [];
    private readonly Dictionary<string, AbstractNum> _lists = [];
    private readonly string? _usualStyle;

    public WordStyles(MainDocumentPart document)
    {
        Theme = new WordTheme(document.ThemePart);

        var styles = document.StyleDefinitionsPart?.Styles;
        foreach (var style in styles?.Elements<Style>() ?? [])
        {
            if (style.StyleId?.Value is not { } id)
                continue;

            _styles[id] = style;
            if (style.Type?.InnerText == "paragraph" && style.Default?.InnerText is "1" or "true" or "on")
                _usualStyle = id;
        }

        var numbering = document.NumberingDefinitionsPart?.Numbering;
        var lists = numbering?.Elements<AbstractNum>().ToLookup(list => list.AbstractNumberId?.InnerText);
        foreach (var number in numbering?.Elements<NumberingInstance>() ?? [])
        {
            if (number.NumberID?.InnerText is { } id && lists?[number.AbstractNumId?.Val?.InnerText].FirstOrDefault() is { } list)
                _lists[id] = list;
        }

        var defaults = styles?.DocDefaults;
        Defaults = new WordLook(
            new WordParagraphStyle().With(defaults?.ParagraphPropertiesDefault?.ParagraphPropertiesBaseStyle, LevelOf),
            new WordTextStyle(10, "Times New Roman").With(defaults?.RunPropertiesDefault?.RunPropertiesBaseStyle, Theme));
    }

    public WordTheme Theme { get; }

    public WordLook Defaults { get; }

    public string? StyleOf(Paragraph paragraph) => paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? _usualStyle;

    /// <param name="around">The look that the table around the paragraph gives it, or the defaults.</param>
    public WordLook LookOf(Paragraph paragraph, WordLook around)
    {
        var look = WithStyle(around, StyleOf(paragraph));
        return look with { Paragraph = look.Paragraph.With(paragraph.ParagraphProperties, LevelOf) };
    }

    public WordTextStyle LookOf(Run run, WordTextStyle paragraph) =>
        WithStyle(Defaults with { Text = paragraph }, run.RunProperties?.RunStyle?.Val?.Value).Text.With(run.RunProperties, Theme);

    public WordLook WithStyle(WordLook look, string? id) => ChainOf(id).Aggregate(look, (current, style) => new WordLook(
        current.Paragraph.With(style.StyleParagraphProperties, LevelOf),
        current.Text.With(style.StyleRunProperties, Theme)));

    /// <summary>Finds a table's own setting, or the one from its style.</summary>
    public T? TableSetting<T>(TableProperties? table) where T : OpenXmlElement =>
        table?.GetFirstChild<T>() ?? ChainOf(table?.TableStyle?.Val?.Value).Reverse()
            .Select(style => style.StyleTableProperties?.GetFirstChild<T>()).FirstOrDefault(setting => setting is not null);

    // The style and the ones it is based on, starting with the most general.
    private IEnumerable<Style> ChainOf(string? id)
    {
        List<Style> chain = [];
        while (id is not null && _styles.TryGetValue(id, out var style) && !chain.Contains(style))
        {
            chain.Add(style);
            id = style.BasedOn?.Val?.Value;
        }

        chain.Reverse();
        return chain;
    }

    private Level? LevelOf(NumberingProperties numbering)
    {
        var level = numbering.NumberingLevelReference?.Val?.InnerText ?? "0";
        return numbering.NumberingId?.Val?.InnerText is { } id && _lists.TryGetValue(id, out var list)
            ? list.Elements<Level>().FirstOrDefault(item => item.LevelIndex?.InnerText == level)
            : null;
    }
}

/// <summary>How a paragraph and its text look before the text's own settings.</summary>
internal record WordLook(WordParagraphStyle Paragraph, WordTextStyle Text);

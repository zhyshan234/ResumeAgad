using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using Groups = DocumentFormat.OpenXml.Office2010.Word.DrawingGroup;
using Places = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using Shapes = DocumentFormat.OpenXml.Office2010.Word.DrawingShape;
using V = DocumentFormat.OpenXml.Vml;

namespace ResumeAgad.Core.Matching;

/// <summary>A picture, shape or text box in a Word file.</summary>
/// <param name="IsInText">Whether it takes a place in a line, like a letter.</param>
/// <param name="Wrapping">Whether text goes beside it, only above and below it, or over it.</param>
internal record WordDrawing(
    double Width, double Height, bool IsInText, WordPlace Across, WordPlace Down, WordWrapping Wrapping,
    ImmutableList<WordShape> Shapes)
{
    /// <summary>Whether it is a line that is as wide as the text around it.</summary>
    public bool IsFullLine { get; init; }
}

/// <param name="From">What the place is measured from, such as page, margin or paragraph.</param>
/// <param name="Align">Such as center, when the file gives no distance.</param>
internal record WordPlace(string From, double Distance = 0, string? Align = null);

internal enum WordWrapping
{
    None,
    Beside,
    AboveAndBelow,
}

/// <param name="Box">Where the shape is inside the drawing.</param>
/// <param name="Content">What is typed in a text box.</param>
/// <param name="PadLeft">The space between the text and each side.</param>
internal record WordShape(PageBox Box, string? Fill, string? Line, OpenXmlElement? Content, double PadLeft, double PadTop);

/// <summary>Reads drawings from a Word file, which has one format for them since Word 2010 and another from before.</summary>
internal static partial class WordDrawings
{
    private const double UsualPadLeft = 7.2;
    private const double UsualPadTop = 3.6;

    public static WordDrawing? From(Drawing drawing, WordTheme theme)
    {
        OpenXmlElement? holder = drawing.Inline is not null ? drawing.Inline : drawing.Anchor;
        var size = holder?.GetFirstChild<Places.Extent>();
        if (holder is null || size?.Cx.ToPoints(WordValues.DrawingUnits) is not { } width
            || size.Cy.ToPoints(WordValues.DrawingUnits) is not { } height)
            return null;

        // Newer files can give a second place as a percentage, which older versions of Word skip. This does too.
        var across = holder.Descendants<Places.HorizontalPosition>().FirstOrDefault(place => place.HasChildren);
        var down = holder.Descendants<Places.VerticalPosition>().FirstOrDefault(place => place.HasChildren);
        var content = holder.GetFirstChild<A.Graphic>()?.GraphicData;
        return new WordDrawing(
            width,
            height,
            drawing.Inline is not null,
            PlaceOf(across, across?.RelativeFrom?.InnerText ?? "column"),
            PlaceOf(down, down?.RelativeFrom?.InnerText ?? "paragraph"),
            holder.ChildElements.Any(child => child is Places.WrapTopBottom) ? WordWrapping.AboveAndBelow
                : holder.ChildElements.Any(child => child is Places.WrapSquare or Places.WrapTight or Places.WrapThrough)
                    ? WordWrapping.Beside
                    : WordWrapping.None,
            content is null ? [] : [.. ShapesIn(content, new PageBox(0, 0, width, height), theme)]);
    }

    /// <summary>Reads the older format.</summary>
    public static WordDrawing? From(Picture picture)
    {
        var shape = picture.ChildElements.FirstOrDefault(child => child is V.Shape or V.Rectangle or V.RoundRectangle);
        if (shape is null)
            return null;

        var settings = StyleSetting().Matches(AttributeOf(shape, "style") ?? "")
            .DistinctBy(match => match.Groups[1].Value)
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value.Trim());
        double width = SizeOf("width"), height = SizeOf("height");
        var content = shape.Descendants<TextBoxContent>().FirstOrDefault();
        var fill = AttributeOf(shape, "filled") is "f" or "false"
            ? null
            : WordValues.ToHex(AttributeOf(shape, "fillcolor")?.Split(' ')[0]);
        return new WordDrawing(
            width,
            height,
            settings.GetValueOrDefault("position") != "absolute",
            new WordPlace(
                settings.GetValueOrDefault("mso-position-horizontal-relative", "text"), SizeOf("margin-left"),
                settings.GetValueOrDefault("mso-position-horizontal")),
            new WordPlace(
                settings.GetValueOrDefault("mso-position-vertical-relative", "text"), SizeOf("margin-top"),
                settings.GetValueOrDefault("mso-position-vertical")),
            shape.Descendants().FirstOrDefault(part => part.LocalName == "wrap") is not { } wrap ? WordWrapping.None
                : AttributeOf(wrap, "type") == "topAndBottom" ? WordWrapping.AboveAndBelow
                : AttributeOf(wrap, "type") is "none" or null ? WordWrapping.None
                : WordWrapping.Beside,
            [new WordShape(new PageBox(0, 0, width, height), fill, null, content, UsualPadLeft, UsualPadTop)])
        {
            IsFullLine = AttributeOf(shape, "hr") is "t" or "true",
        };

        double SizeOf(string name) => InPoints(settings.GetValueOrDefault(name));
    }

    private static WordPlace PlaceOf(OpenXmlElement? place, string from) => new(
        from,
        WordValues.ToPoints(place?.GetFirstChild<Places.PositionOffset>()?.InnerText, WordValues.DrawingUnits) ?? 0,
        place?.ChildElements.FirstOrDefault(child => child is Places.HorizontalAlignment or Places.VerticalAlignment)?.InnerText);

    private static IEnumerable<WordShape> ShapesIn(OpenXmlElement holder, PageBox box, WordTheme theme)
    {
        foreach (var child in holder.ChildElements)
        {
            if (child is Shapes.WordprocessingShape shape)
            {
                yield return ShapeFrom(shape, box, theme);
            }
            else if (child is Groups.WordprocessingGroup or Groups.GroupShape)
            {
                foreach (var inner in ShapesInGroup(child, box, theme))
                    yield return inner;
            }
        }
    }

    // Shapes in a group are placed in the group's own units, which can be any size.
    private static IEnumerable<WordShape> ShapesInGroup(OpenXmlElement group, PageBox box, WordTheme theme)
    {
        var units = group.GetFirstChild<Groups.GroupShapeProperties>()?.TransformGroup;
        var start = (X: units?.ChildOffset?.X.ToPoints(1) ?? 0, Y: units?.ChildOffset?.Y.ToPoints(1) ?? 0);
        var size = units?.ChildExtents;
        var scale = (
            X: size?.Cx.ToPoints(1) is > 0 and var width ? box.Width / width : 1 / WordValues.DrawingUnits,
            Y: size?.Cy.ToPoints(1) is > 0 and var height ? box.Height / height : 1 / WordValues.DrawingUnits);

        foreach (var child in group.ChildElements)
        {
            if (child is Shapes.WordprocessingShape shape)
            {
                var place = shape.GetFirstChild<Shapes.ShapeProperties>()?.Transform2D;
                yield return ShapeFrom(shape, Inside(place?.Offset, place?.Extents), theme);
            }
            else if (child is Groups.GroupShape inner)
            {
                var place = inner.GetFirstChild<Groups.GroupShapeProperties>()?.TransformGroup;
                foreach (var found in ShapesInGroup(inner, Inside(place?.Offset, place?.Extents), theme))
                    yield return found;
            }
        }

        PageBox Inside(A.Offset? offset, A.Extents? size)
        {
            var left = box.Left + ((offset?.X.ToPoints(1) ?? 0) - start.X) * scale.X;
            var top = box.Top + ((offset?.Y.ToPoints(1) ?? 0) - start.Y) * scale.Y;
            return new PageBox(
                left, top, left + (size?.Cx.ToPoints(1) ?? 0) * scale.X, top + (size?.Cy.ToPoints(1) ?? 0) * scale.Y);
        }
    }

    private static WordShape ShapeFrom(Shapes.WordprocessingShape shape, PageBox box, WordTheme theme)
    {
        var own = shape.GetFirstChild<Shapes.ShapeProperties>();
        var style = shape.GetFirstChild<Shapes.ShapeStyle>();
        var text = shape.GetFirstChild<Shapes.TextBodyProperties>();
        var outline = own?.GetFirstChild<A.Outline>();

        // A shape without its own color has one from its style, unless it says it has none.
        var fill = own?.GetFirstChild<A.NoFill>() is not null ? null
            : theme.ColorIn(own?.GetFirstChild<A.SolidFill>())
                ?? (style?.FillReference?.Index?.InnerText is null or "0" ? null : theme.ColorIn(style.FillReference));
        var line = outline?.GetFirstChild<A.NoFill>() is not null ? null
            : theme.ColorIn(outline?.GetFirstChild<A.SolidFill>())
                ?? (style?.LineReference?.Index?.InnerText is null or "0" ? null : theme.ColorIn(style.LineReference));
        return new WordShape(
            box,
            fill,
            line,
            shape.Descendants<TextBoxContent>().FirstOrDefault(),
            text?.LeftInset.ToPoints(WordValues.DrawingUnits) ?? UsualPadLeft,
            text?.TopInset.ToPoints(WordValues.DrawingUnits) ?? UsualPadTop);
    }

    private static string? AttributeOf(OpenXmlElement element, string name) =>
        element.GetAttributes().FirstOrDefault(attribute => attribute.LocalName == name).Value;

    private static double InPoints(string? size)
    {
        var match = Size().Match(size ?? "");
        if (!match.Success)
            return 0;

        return double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * match.Groups[2].Value switch
        {
            "in" => 72,
            "cm" => 72 / 2.54,
            "mm" => 72 / 25.4,
            "px" => 0.75,
            _ => 1,
        };
    }

    [GeneratedRegex(@"([\w-]+)\s*:\s*([^;]+)")]
    private static partial Regex StyleSetting();

    [GeneratedRegex(@"^(-?\d{0,6}\.?\d+)(\w*)$")]
    private static partial Regex Size();
}

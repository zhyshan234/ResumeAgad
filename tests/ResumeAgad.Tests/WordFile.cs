using System.IO.Compression;
using System.Text;

namespace ResumeAgad.Tests;

/// <summary>Writes small Word files by hand. All of the text in them is made up.</summary>
public static class WordFile
{
    private const string Names =
        """
        xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
        xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing"
        xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"
        xmlns:wps="http://schemas.microsoft.com/office/word/2010/wordprocessingShape"
        xmlns:wpg="http://schemas.microsoft.com/office/word/2010/wordprocessingGroup"
        xmlns:v="urn:schemas-microsoft-com:vml" xmlns:o="urn:schemas-microsoft-com:office:office"
        xmlns:w10="urn:schemas-microsoft-com:office:word"
        """;

    private const string Theme =
        """
        <a:theme xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" name="Test"><a:themeElements>
        <a:clrScheme name="Test"><a:dk1><a:sysClr val="windowText" lastClr="000000"/></a:dk1><a:lt1><a:sysClr val="window" lastClr="FFFFFF"/></a:lt1>
        <a:dk2><a:srgbClr val="1F3864"/></a:dk2><a:lt2><a:srgbClr val="EEEEEE"/></a:lt2><a:accent1><a:srgbClr val="4060A0"/></a:accent1></a:clrScheme>
        <a:fontScheme name="Test"><a:majorFont><a:latin typeface="Georgia"/></a:majorFont><a:minorFont><a:latin typeface="Arial"/></a:minorFont></a:fontScheme>
        </a:themeElements></a:theme>
        """;

    /// <summary>A Letter page with one-inch margins.</summary>
    public const string Page = """<w:pgSz w:w="12240" w:h="15840"/><w:pgMar w:top="1440" w:right="1440" w:bottom="1440" w:left="1440" w:header="720"/>""";

    /// <param name="body">What comes before the page settings.</param>
    /// <param name="page">The page settings.</param>
    /// <param name="styles">The content of the styles part. Without defaults, text is Times New Roman 10.</param>
    /// <param name="header">The content of a header, whose id is rHeader.</param>
    public static byte[] Create(string body, string page = Page, string styles = "", string numbering = "", string header = "")
    {
        const string types = "application/vnd.openxmlformats-officedocument.wordprocessingml.";
        (string Name, string Text, string Type, string Relation)[] parts =
        [
            ("styles", $"<w:styles {Names}>{styles}</w:styles>", types + "styles+xml", "styles"),
            ("numbering", $"<w:numbering {Names}>{numbering}</w:numbering>", types + "numbering+xml", "numbering"),
            ("header", $"<w:hdr {Names}>{header}<w:p/></w:hdr>", types + "header+xml", "header"),
            ("theme", Theme, "application/vnd.openxmlformats-officedocument.theme+xml", "theme"),
        ];
        const string relations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";
        const string package = "http://schemas.openxmlformats.org/package/2006/";

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add("[Content_Types].xml",
                $"""<Types xmlns="{package}content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>"""
                + $"""<Override PartName="/word/document.xml" ContentType="{types}document.main+xml"/>"""
                + string.Concat(parts.Select(part => $"""<Override PartName="/word/{part.Name}.xml" ContentType="{part.Type}"/>""")) + "</Types>");
            Add("_rels/.rels",
                $"""<Relationships xmlns="{package}relationships"><Relationship Id="r1" Type="{relations}officeDocument" Target="word/document.xml"/></Relationships>""");
            Add("word/_rels/document.xml.rels",
                $"""<Relationships xmlns="{package}relationships">"""
                + string.Concat(parts.Select(part =>
                    $"""<Relationship Id="r{char.ToUpper(part.Name[0])}{part.Name[1..]}" Type="{relations}{part.Relation}" Target="{part.Name}.xml"/>"""))
                + "</Relationships>");
            Add("word/document.xml",
                $"""<w:document {Names} mc:Ignorable=""><w:body>{body}<w:sectPr>{page}</w:sectPr></w:body></w:document>""");
            foreach (var part in parts)
                Add($"word/{part.Name}.xml", part.Text);

            void Add(string name, string text)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                writer.Write(text);
            }
        }

        return stream.ToArray();
    }

    /// <summary>A paragraph with one text.</summary>
    public static string Write(string text, string settings = "", string textSettings = "") =>
        $"<w:p><w:pPr>{settings}</w:pPr>{Run(text, textSettings)}</w:p>";

    public static string Run(string text, string settings = "") =>
        $"""<w:r><w:rPr>{settings}</w:rPr><w:t xml:space="preserve">{text}</w:t></w:r>""";

    /// <summary>A table whose columns have these widths in points. Each row has the content of its cells.</summary>
    public static string Table(int[] widths, string settings, params string[][] rows) =>
        $"<w:tbl><w:tblPr>{settings}</w:tblPr><w:tblGrid>{string.Concat(widths.Select(width => $"""<w:gridCol w:w="{width * 20}"/>"""))}</w:tblGrid>"
        + string.Concat(rows.Select(row => $"<w:tr>{string.Concat(row.Select(cell => $"<w:tc>{cell}</w:tc>"))}</w:tr>")) + "</w:tbl>";

    /// <summary>A drawing that is placed on the page, in points from its top left corner.</summary>
    /// <param name="content">A shape or a group of them.</param>
    public static string Anchor(int left, int top, int width, int height, string content, string wrap = "<wp:wrapNone/>") =>
        $"""
        <w:r><mc:AlternateContent><mc:Choice Requires="wps"><w:drawing><wp:anchor>
        <wp:positionH relativeFrom="page"><wp:posOffset>{left * 12700}</wp:posOffset></wp:positionH>
        <wp:positionV relativeFrom="page"><wp:posOffset>{top * 12700}</wp:posOffset></wp:positionV>
        <wp:extent cx="{width * 12700}" cy="{height * 12700}"/>{wrap}<wp:docPr id="1" name="Shape"/>
        <a:graphic><a:graphicData uri="http://schemas.microsoft.com/office/word/2010/wordprocessingShape">{content}</a:graphicData></a:graphic>
        </wp:anchor></w:drawing></mc:Choice><mc:Fallback><w:pict><v:shape><v:textbox><w:txbxContent>{Write("Older version")}</w:txbxContent></v:textbox></v:shape></w:pict></mc:Fallback></mc:AlternateContent></w:r>
        """;

    /// <param name="text">The paragraphs of a text box, if it is one.</param>
    /// <param name="look">The shape's place in a group, form and colors.</param>
    public static string Shape(string text = "", string look = "") =>
        $"<wps:wsp><wps:cNvSpPr/><wps:spPr>{look}</wps:spPr>{(text == "" ? "" : $"<wps:txbx><w:txbxContent>{text}</w:txbxContent></wps:txbx>")}<wps:bodyPr/></wps:wsp>";
}

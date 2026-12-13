using System.IO.Compression;
using System.Security;
using System.Text;
using AuroraPlan.Models;

namespace AuroraPlan.Services;

/// <summary>
/// Esportazione .docx (OOXML) senza dipendenze esterne: i blocchi sono gli stessi
/// dell'anteprima e del PDF, così i tre formati restano allineati.
/// </summary>
public static class CharterDocxExporter
{
    private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static void Export(ProjectCharter charter, string path)
    {
        var blocks = CharterDocumentBuilder.Build(charter);
        var body = new StringBuilder();
        body.Append("<w:document xmlns:w=\"").Append(W).Append("\">");
        body.Append("<w:body>");
        body.Append(Paragraph(CharterDocumentBuilder.DocumentTitle, "Title"));
        body.Append(Paragraph(CharterDocumentBuilder.DocumentSubtitle, style: null,
            color: "5E707A", size: 18, italic: true));

        foreach (var block in blocks)
        {
            body.Append(Paragraph(block.Title, "Heading1"));
            if (block.HasTable) body.Append(TableXml(block.Table));
            else foreach (var line in block.Lines) body.Append(Paragraph(line));
        }

        body.Append("<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/>" +
                    "<w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\"/>" +
                    "</w:sectPr></w:body></w:document>");

        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(zip, "[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
            "</Types>");
        Write(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
            "</Relationships>");
        Write(zip, "word/document.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + body);
        Write(zip, "word/styles.xml", StylesXml);
    }

    private static string Paragraph(string text, string? style = null, string? color = null,
        int size = 20, bool bold = false, bool italic = false)
    {
        var pPr = style == null ? "" : $"<w:pPr><w:pStyle w:val=\"{style}\"/></w:pPr>";
        var rPr = new StringBuilder("<w:rPr>");
        if (bold) rPr.Append("<w:b/>");
        if (italic) rPr.Append("<w:i/>");
        if (color != null) rPr.Append($"<w:color w:val=\"{color}\"/>");
        rPr.Append($"<w:sz w:val=\"{size}\"/><w:szCs w:val=\"{size}\"/></w:rPr>");
        return $"<w:p>{pPr}<w:r>{rPr}<w:t xml:space=\"preserve\">{Esc(text)}</w:t></w:r></w:p>";
    }

    private static string TableXml(List<string[]> rows)
    {
        var cols = rows.Max(r => r.Length);
        var widths = cols == 4 ? new[] { 2200, 3000, 2200, 2238 } : new[] { 3200, 6438 };
        var sb = new StringBuilder("<w:tbl><w:tblPr><w:tblW w:w=\"0\" w:type=\"auto\"/><w:tblBorders>");
        foreach (var side in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
            sb.Append($"<w:{side} w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"BFC9CE\"/>");
        sb.Append("</w:tblBorders></w:tblPr>");
        foreach (var width in widths) sb.Append($"<w:gridCol w:w=\"{width}\"/>");

        for (var i = 0; i < rows.Count; i++)
        {
            sb.Append("<w:tr>");
            for (var c = 0; c < cols; c++)
            {
                var value = c < rows[i].Length ? rows[i][c] : "";
                var shade = i == 0 ? "<w:shd w:val=\"clear\" w:fill=\"EEF4F5\"/>" : "";
                sb.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{widths[c]}\" w:type=\"dxa\"/>{shade}</w:tcPr>");
                sb.Append("<w:p><w:r>");
                if (i == 0) sb.Append("<w:rPr><w:b/><w:color w:val=\"176E78\"/></w:rPr>");
                sb.Append($"<w:t xml:space=\"preserve\">{Esc(value)}</w:t></w:r></w:p></w:tc>");
            }
            sb.Append("</w:tr>");
        }
        return sb.Append("</w:tbl>").ToString();
    }

    private static string Esc(string text) => SecurityElement.Escape(text ?? "") ?? "";

    private static void Write(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private const string StylesXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
        "<w:docDefaults><w:rPrDefault><w:rPr>" +
        "<w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/><w:sz w:val=\"20\"/><w:szCs w:val=\"20\"/>" +
        "</w:rPr></w:rPrDefault></w:docDefaults>" +
        "<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/></w:style>" +
        "<w:style w:type=\"paragraph\" w:styleId=\"Title\"><w:name w:val=\"Title\"/>" +
        "<w:pPr><w:jc w:val=\"center\"/><w:spacing w:after=\"120\"/></w:pPr>" +
        "<w:rPr><w:b/><w:color w:val=\"176E78\"/><w:sz w:val=\"36\"/><w:szCs w:val=\"36\"/></w:rPr></w:style>" +
        "<w:style w:type=\"paragraph\" w:styleId=\"Heading1\"><w:name w:val=\"heading 1\"/>" +
        "<w:pPr><w:keepNext/><w:spacing w:before=\"240\" w:after=\"100\"/></w:pPr>" +
        "<w:rPr><w:b/><w:color w:val=\"176E78\"/><w:sz w:val=\"24\"/><w:szCs w:val=\"24\"/></w:rPr></w:style>" +
        "</w:styles>";
}

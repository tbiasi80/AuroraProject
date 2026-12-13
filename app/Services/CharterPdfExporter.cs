using System.Globalization;
using System.IO;
using System.Text;
using AuroraPlan.Models;

namespace AuroraPlan.Services;

/// <summary>
/// Esportazione PDF senza dipendenze esterne: usa i font Type1 standard di Windows
/// e gli stessi blocchi del documento usati per l'anteprima.
/// </summary>
public static class CharterPdfExporter
{
    private const float PageW = 595.28f;   // A4 in point
    private const float PageH = 841.89f;
    private const float Margin = 46f;
    private const float BodySize = 9f;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static void Export(ProjectCharter charter, string path)
    {
        var blocks = CharterDocumentBuilder.Build(charter);
        var pages = Layout(blocks, charter.DisplayName);
        WritePdf(pages, path);
    }

    // ---------- layout ----------

    private static List<StringBuilder> Layout(List<CharterBlock> blocks, string projectName)
    {
        var pages = new List<StringBuilder>();
        var content = NewPage(pages, projectName, 1);
        float y = PageH - Margin - 34;

        foreach (var block in blocks)
        {
            if (y < 130) content = NewPage(pages, projectName, pages.Count + 1, ref y);

            Text(content, Margin, y, 11, true, block.Title, "0.10 0.45 0.52");
            y -= 19;

            if (block.HasTable)
            {
                y = DrawTable(content, block.Table, y, pages, projectName);
            }
            else
            {
                foreach (var raw in block.Lines)
                {
                    var indent = raw.StartsWith("    ", StringComparison.Ordinal);
                    var text = indent ? raw[4..] : raw;
                    var width = PageW - 2 * Margin - (indent ? 14 : 0);
                    foreach (var line in Wrap(text, width, BodySize, false))
                    {
                        if (y < Margin + 18) content = NewPage(pages, projectName, pages.Count + 1, ref y);
                        Text(content, Margin + (indent ? 14 : 0), y, BodySize, false, line);
                        y -= 12.5f;
                    }
                }
            }
            y -= 10;
        }

        for (var i = 0; i < pages.Count; i++)
            Footer(pages[i], projectName, i + 1, pages.Count);

        return pages;
    }

    private static StringBuilder NewPage(List<StringBuilder> pages, string projectName, int number)
    {
        float dummy = 0;
        return NewPage(pages, projectName, number, ref dummy);
    }

    private static StringBuilder NewPage(List<StringBuilder> pages, string projectName, int number, ref float y)
    {
        var page = new StringBuilder();
        page.AppendLine("0.10 0.45 0.52 rg");
        Text(page, Margin, PageH - Margin - 10, 17, true, CharterDocumentBuilder.DocumentTitle, "0.08 0.40 0.47");
        Text(page, Margin, PageH - Margin - 27, 8, false, CharterDocumentBuilder.DocumentSubtitle, "0.35 0.42 0.48");
        Line(page, Margin, PageH - Margin - 36, PageW - Margin, PageH - Margin - 36);
        pages.Add(page);
        y = PageH - Margin - 58;
        return page;
    }

    private static float DrawTable(StringBuilder content, List<string[]> rows, float y,
        List<StringBuilder> pages, string projectName)
    {
        var colCount = rows.Max(r => r.Length);
        var available = PageW - 2 * Margin - 8;
        var widths = colCount == 4
            ? new[] { available * 0.23f, available * 0.29f, available * 0.22f, available * 0.26f }
            : new[] { available * 0.33f, available * 0.67f };

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var cells = new List<List<string>>();
            var lines = 1;
            for (var c = 0; c < colCount; c++)
            {
                var value = c < rows[rowIndex].Length ? rows[rowIndex][c] : "";
                var wrapped = Wrap(value, widths[c] - 8, BodySize, false);
                if (wrapped.Count == 0) wrapped.Add("");
                cells.Add(wrapped);
                lines = Math.Max(lines, wrapped.Count);
            }

            var height = lines * 11.5f + 7;
            if (y - height < Margin + 18)
            {
                content = NewPage(pages, projectName, pages.Count + 1, ref y);
                Line(content, Margin, y + 4, PageW - Margin, y + 4);
            }

            var isHeader = rowIndex == 0;
            if (isHeader)
            {
                content.AppendLine("0.93 0.95 0.96 rg");
                Rect(content, Margin, y - height + 4, PageW - 2 * Margin, height);
            }

            var x = Margin + 4;
            for (var c = 0; c < cells.Count; c++)
            {
                var cy = y - 3;
                foreach (var line in cells[c])
                {
                    Text(content, x, cy, BodySize, isHeader, line, isHeader ? "0.10 0.30 0.35" : null);
                    cy -= 11.5f;
                }
                x += widths[c];
            }
            Line(content, Margin, y - height + 4, PageW - Margin, y - height + 4, "0.78 0.82 0.85", 0.4f);
            y -= height;
        }
        return y - 6;
    }

    private static void Footer(StringBuilder content, string projectName, int page, int total)
    {
        Line(content, Margin, 52, PageW - Margin, 52, "0.80 0.84 0.87", 0.4f);
        Text(content, Margin, 38, 7.5f, false, $"Project Charter — {projectName}", "0.42 0.48 0.52");
        Text(content, PageW - Margin - 60, 38, 7.5f, false, $"Pagina {page} di {total}", "0.42 0.48 0.52");
    }

    // ---------- primitive PDF ----------

    private static void Text(StringBuilder sb, float x, float y, float size, bool bold, string text, string? color = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        sb.AppendLine(color != null ? $"{color} rg" : "0.12 0.16 0.20 rg");
        sb.AppendLine("BT");
        sb.AppendLine($"/F{(bold ? 2 : 1)} {F(size)} Tf");
        sb.AppendLine($"1 0 0 1 {F(x)} {F(y)} Tm");
        sb.AppendLine($"({Escape(text)}) Tj");
        sb.AppendLine("ET");
    }

    private static void Line(StringBuilder sb, float x1, float y1, float x2, float y2, string color = "0.55 0.62 0.68", float width = 0.6f)
    {
        sb.AppendLine($"{color} RG {F(width)} w");
        sb.AppendLine($"{F(x1)} {F(y1)} m {F(x2)} {F(y2)} l S");
    }

    private static void Rect(StringBuilder sb, float x, float y, float w, float h)
    {
        sb.AppendLine($"{F(x)} {F(y)} {F(w)} {F(h)} re f");
    }

    private static string F(float value) => value.ToString("0.00", Inv);

    private static string Escape(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            var c = ch switch
            {
                '’' or '‘' => '\'',
                '“' or '”' => '"',
                '–' or '—' => '-',
                '…' => '.',
                '€' => (char)128,   // WinAnsiEncoding
                _ => ch
            };
            if (c is > (char)255) c = '?';
            if (c is '(' or ')' or '\\') sb.Append('\\');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static List<string> Wrap(string text, float maxWidth, float size, bool bold)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var unit = size * (bold ? 0.55f : 0.50f);
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (candidate.Length * unit > maxWidth && current.Length > 0)
            {
                result.Add(current.ToString());
                current.Clear().Append(word);
            }
            else current.Append(current.Length == 0 ? word : " " + word);
        }
        if (current.Length > 0) result.Add(current.ToString());
        return result.Count == 0 ? new List<string> { "" } : result;
    }

    // ---------- scrittura file ----------

    private static void WritePdf(List<StringBuilder> pages, string path)
    {
        var latin = Encoding.Latin1;
        var objects = new List<byte[]>();
        void Add(string text) => objects.Add(latin.GetBytes(text));

        Add("<< /Type /Catalog /Pages 2 0 R >>");

        var kids = string.Join(" ", pages.Select((_, i) => $"{5 + i * 2} 0 R"));
        Add($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>");
        Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (var i = 0; i < pages.Count; i++)
        {
            var contentId = 6 + i * 2;
            Add("<< /Type /Page /Parent 2 0 R " +
                $"/MediaBox [0 0 {F(PageW)} {F(PageH)}] " +
                "/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> " +
                $"/Contents {contentId} 0 R >>");

            var stream = latin.GetBytes(pages[i].ToString());
            Add($"<< /Length {stream.Length} >>\nstream\n" + pages[i] + "\nendstream");
        }

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        void Write(string s)
        {
            var bytes = latin.GetBytes(s);
            fs.Write(bytes, 0, bytes.Length);
        }

        Write("%PDF-1.4\n");
        var offsets = new long[objects.Count + 1];
        for (var i = 0; i < objects.Count; i++)
        {
            offsets[i + 1] = fs.Position;
            Write($"{i + 1} 0 obj\n");
            fs.Write(objects[i], 0, objects[i].Length);
            Write("\nendobj\n");
        }

        var xref = fs.Position;
        Write($"xref\n0 {objects.Count + 1}\n");
        Write("0000000000 65535 f \n");
        for (var i = 1; i <= objects.Count; i++)
            Write($"{offsets[i]:0000000000} 00000 n \n");
        Write($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }
}

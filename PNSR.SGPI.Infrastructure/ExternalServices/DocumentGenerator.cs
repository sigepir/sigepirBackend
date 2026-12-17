using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Generador de documentos oficiales en servidor (PDF 1.4 válido, DOCX OpenXML, XLSX OpenXML, CSV, TSV, TXT)
/// sin dependencias comerciales restrictivas.
/// </summary>
public sealed class DocumentGenerator : IDocumentGenerator
{
    public byte[] GenerateAyudaMemoriaTxt(AyudaMemoriaDto data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("MINISTERIO DE VIVIENDA, CONSTRUCCION Y SANEAMIENTO");
        sb.AppendLine("PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)");
        sb.AppendLine($"AYUDA MEMORIA ({data.Tipo.ToUpperInvariant()}) — CODIGO: {data.CodigoVerificacion}");
        sb.AppendLine($"FECHA DE CORTE: {data.FechaCorte:dd/MM/yyyy}");
        sb.AppendLine(new string('=', 72));
        sb.AppendLine($"CUI: {data.Cui}");
        sb.AppendLine($"PROYECTO: {data.NombreOficial}");
        sb.AppendLine($"UNIDAD ORGANICA: {data.Uo} | ETAPA: {data.Etapa} | ESTADO: {data.Estado}");
        sb.AppendLine();
        sb.AppendLine("RESUMEN EJECUTIVO:");
        sb.AppendLine(data.ResumenEjecutivo);
        sb.AppendLine();
        sb.AppendLine("ACCIONES RECOMENDADAS:");
        foreach (var acc in data.AccionesRecomendadas) sb.AppendLine($" - {acc}");
        sb.AppendLine();
        sb.AppendLine($"RIESGOS PRINCIPALES ({data.RiesgosPrincipales.Count}):");
        foreach (var r in data.RiesgosPrincipales) sb.AppendLine($" - [{r.Nivel}] {r.Codigo}: {r.Evento} (Puntaje: {r.Puntaje:0.000})");
        sb.AppendLine();
        sb.AppendLine($"HITOS PENDIENTES ({data.HitosPendientes.Count}):");
        foreach (var h in data.HitosPendientes) sb.AppendLine($" - {h.Codigo}: {h.Descripcion} (Prog: {h.FechaProgramada:dd/MM/yyyy})");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] GenerateAyudaMemoriaPdf(AyudaMemoriaDto data)
    {
        var titulo = data.Tipo.Equals("AMR", StringComparison.OrdinalIgnoreCase)
            ? "AYUDA MEMORIA DE RIESGOS"
            : "AYUDA MEMORIA EJECUTIVA";

        var blocks = new List<PdfBlock>
        {
            new(PdfBlockKind.Title, titulo),
            new(PdfBlockKind.Meta, $"CUI {data.Cui}  |  Fecha de corte: {data.FechaCorte:dd/MM/yyyy}  |  Verificacion: {data.CodigoVerificacion}"),
            new(PdfBlockKind.Subtitle, data.NombreOficial),
            new(PdfBlockKind.Meta, $"Unidad Organica: {data.Uo}  |  Etapa: {data.Etapa}  |  Estado: {data.Estado}"),
            new(PdfBlockKind.Section, "1. RESUMEN EJECUTIVO"),
            new(PdfBlockKind.Body, string.IsNullOrWhiteSpace(data.ResumenEjecutivo) ? "Sin resumen ejecutivo registrado." : data.ResumenEjecutivo),
            new(PdfBlockKind.Section, $"2. ACCIONES RECOMENDADAS ({data.AccionesRecomendadas.Count})")
        };

        if (data.AccionesRecomendadas.Count == 0)
            blocks.Add(new(PdfBlockKind.Muted, "Sin acciones recomendadas registradas para el corte."));
        else
            foreach (var acc in data.AccionesRecomendadas)
                blocks.Add(new(PdfBlockKind.Bullet, acc));

        blocks.Add(new(PdfBlockKind.Section, $"3. RIESGOS PRINCIPALES ({data.RiesgosPrincipales.Count})"));
        if (data.RiesgosPrincipales.Count == 0)
            blocks.Add(new(PdfBlockKind.Muted, "Sin riesgos activos registrados."));
        else
            foreach (var r in data.RiesgosPrincipales)
                blocks.Add(new(PdfBlockKind.Bullet, $"[{r.Nivel}] {r.Codigo} ({r.Puntaje:0.000} · {r.Estado}): {r.Evento}"));

        blocks.Add(new(PdfBlockKind.Section, $"4. HITOS PENDIENTES ({data.HitosPendientes.Count})"));
        if (data.HitosPendientes.Count == 0)
            blocks.Add(new(PdfBlockKind.Muted, "Sin hitos pendientes registrados."));
        else
            foreach (var h in data.HitosPendientes)
                blocks.Add(new(PdfBlockKind.Bullet, $"{h.Codigo} (Prog. {h.FechaProgramada:dd/MM/yyyy} · {h.Estado}): {h.Descripcion}"));

        blocks.Add(new(PdfBlockKind.Section, $"5. COMPROMISOS VIGENTES ({data.CompromisosVigentes.Count})"));
        if (data.CompromisosVigentes.Count == 0)
            blocks.Add(new(PdfBlockKind.Muted, "Sin compromisos vigentes registrados."));
        else
            foreach (var c in data.CompromisosVigentes)
                blocks.Add(new(PdfBlockKind.Bullet, $"{c.Codigo} [{c.Est} · Lim. {c.F:dd/MM/yyyy} · Resp. {c.Resp}]: {c.Dec}"));

        var footerLeft = $"Codigo: {data.CodigoVerificacion} · Corte: {data.FechaCorte:dd/MM/yyyy} · Uso interno PNSR — MVCS";
        return BuildInstitutionalPdf(blocks, footerLeft);
    }

    public byte[] GenerateAyudaMemoriaDocx(AyudaMemoriaDto data)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(zip, "[Content_Types].xml",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");

            WriteZipEntry(zip, "_rels/.rels",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");

            var paragraphs = new StringBuilder();
            void AddPara(string text) => paragraphs.Append($"<w:p><w:r><w:t xml:space=\"preserve\">{SecurityElement.Escape(text)}</w:t></w:r></w:p>");

            AddPara("BORRADOR EDITABLE — PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)");
            AddPara($"Ayuda Memoria ({data.Tipo.ToUpperInvariant()}) — Código: {data.CodigoVerificacion} — Corte: {data.FechaCorte:dd/MM/yyyy}");
            AddPara($"CUI {data.Cui}: {data.NombreOficial}");
            AddPara($"UO: {data.Uo} | Etapa: {data.Etapa} | Estado: {data.Estado}");
            AddPara($"Resumen Ejecutivo: {data.ResumenEjecutivo}");
            foreach (var acc in data.AccionesRecomendadas) AddPara($"• {acc}");
            foreach (var r in data.RiesgosPrincipales) AddPara($"[Riesgo {r.Nivel}] {r.Codigo}: {r.Evento}");

            var docXml = $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{paragraphs}</w:body></w:document>""";
            WriteZipEntry(zip, "word/document.xml", docXml);
        }
        return ms.ToArray();
    }

    public byte[] GenerateTabularXlsx(string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(zip, "[Content_Types].xml",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");

            WriteZipEntry(zip, "_rels/.rels",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");

            WriteZipEntry(zip, "xl/_rels/workbook.xml.rels",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");

            WriteZipEntry(zip, "xl/workbook.xml",
                $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="{SecurityElement.Escape(Truncate(sheetName, 31))}" sheetId="1" r:id="rId1"/></sheets></workbook>""");

            var sheetRows = new StringBuilder();
            void AppendRow(int rowIdx, IReadOnlyList<string> cells)
            {
                sheetRows.Append($"<row r=\"{rowIdx}\">");
                for (var c = 0; c < cells.Count; c++)
                {
                    var val = SecurityElement.Escape(cells[c] ?? string.Empty);
                    sheetRows.Append($"<c t=\"inlineStr\"><is><t>{val}</t></is></c>");
                }
                sheetRows.Append("</row>");
            }

            AppendRow(1, headers);
            for (var i = 0; i < rows.Count; i++) AppendRow(i + 2, rows[i]);

            WriteZipEntry(zip, "xl/worksheets/sheet1.xml",
                $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>{sheetRows}</sheetData></worksheet>""");
        }
        return ms.ToArray();
    }

    public byte[] GenerateDelimited(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows, char delimiter)
    {
        var sb = new StringBuilder();
        string Escape(string val)
        {
            var s = val ?? string.Empty;
            if (delimiter == ',' && (s.Contains(',') || s.Contains('"') || s.Contains('\n')))
                return $"\"{s.Replace("\"", "\"\"")}\"";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }

        sb.AppendLine(string.Join(delimiter, headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(delimiter, row.Select(Escape)));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
    {
        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
    }

    private static string Truncate(string value, int maxLen)
        => string.IsNullOrEmpty(value) || value.Length <= maxLen ? value : value[..(maxLen - 3)] + "...";

    private enum PdfBlockKind { Title, Subtitle, Meta, Section, Body, Bullet, Muted }
    private sealed record PdfBlock(PdfBlockKind Kind, string Text);

    private static byte[] BuildInstitutionalPdf(IReadOnlyList<PdfBlock> blocks, string footerLeft)
    {
        const double pageW = 595;
        const double pageH = 842;
        const double marginX = 44;
        const double contentW = pageW - marginX * 2;
        const double topStartY = 762;
        const double bottomLimitY = 56;
        static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        var pages = new List<StringBuilder>();
        StringBuilder cur = StartPage();
        double y = topStartY;

        StringBuilder StartPage()
        {
            var sb = new StringBuilder();
            // Banda superior institucional (azul MVCS/PNSR + línea roja nacional)
            sb.AppendLine("0.043 0.416 0.761 rg");
            sb.AppendLine($"0 {N(pageH - 54)} {N(pageW)} 54 re f");
            sb.AppendLine("0.875 0.063 0.129 rg");
            sb.AppendLine($"0 {N(pageH - 57)} {N(pageW)} 3 re f");
            sb.AppendLine("1 1 1 rg");
            sb.AppendLine($"BT /F2 9 Tf {N(marginX)} {N(pageH - 24)} Td ({EscapePdfWinAnsi("MINISTERIO DE VIVIENDA, CONSTRUCCIÓN Y SANEAMIENTO")}) Tj ET");
            sb.AppendLine($"BT /F1 8 Tf {N(marginX)} {N(pageH - 38)} Td ({EscapePdfWinAnsi("Programa Nacional de Saneamiento Rural (PNSR) · SIGEPIR")}) Tj ET");
            pages.Add(sb);
            return sb;
        }

        void EnsureSpace(double needed)
        {
            if (y - needed < bottomLimitY)
            {
                cur = StartPage();
                y = topStartY;
            }
        }

        foreach (var block in blocks)
        {
            switch (block.Kind)
            {
                case PdfBlockKind.Title:
                    EnsureSpace(24);
                    cur.AppendLine("0.086 0.212 0.361 rg");
                    cur.AppendLine($"BT /F2 14 Tf {N(marginX)} {N(y)} Td ({EscapePdfWinAnsi(block.Text)}) Tj ET");
                    y -= 20;
                    break;

                case PdfBlockKind.Subtitle:
                {
                    var wrapped = WrapText(block.Text, 88);
                    EnsureSpace(wrapped.Count * 13 + 6);
                    cur.AppendLine("0.169 0.200 0.255 rg");
                    foreach (var line in wrapped)
                    {
                        cur.AppendLine($"BT /F2 9.5 Tf {N(marginX)} {N(y)} Td ({EscapePdfWinAnsi(line)}) Tj ET");
                        y -= 13;
                    }
                    y -= 2;
                    break;
                }

                case PdfBlockKind.Meta:
                {
                    var wrapped = WrapText(block.Text, 96);
                    EnsureSpace(wrapped.Count * 12 + 4);
                    cur.AppendLine("0.357 0.396 0.459 rg");
                    foreach (var line in wrapped)
                    {
                        cur.AppendLine($"BT /F1 8.5 Tf {N(marginX)} {N(y)} Td ({EscapePdfWinAnsi(line)}) Tj ET");
                        y -= 12;
                    }
                    y -= 4;
                    break;
                }

                case PdfBlockKind.Section:
                    EnsureSpace(28);
                    y -= 4;
                    cur.AppendLine("0.910 0.949 0.988 rg");
                    cur.AppendLine($"{N(marginX)} {N(y - 4)} {N(contentW)} 18 re f");
                    cur.AppendLine("0.043 0.416 0.761 rg");
                    cur.AppendLine($"{N(marginX)} {N(y - 4)} 3 18 re f");
                    cur.AppendLine("0.086 0.212 0.361 rg");
                    cur.AppendLine($"BT /F2 9.5 Tf {N(marginX + 8)} {N(y + 1)} Td ({EscapePdfWinAnsi(block.Text)}) Tj ET");
                    y -= 18;
                    break;

                case PdfBlockKind.Body:
                {
                    var wrapped = WrapText(block.Text, 92);
                    cur.AppendLine("0.169 0.200 0.255 rg");
                    foreach (var line in wrapped)
                    {
                        EnsureSpace(13);
                        cur.AppendLine($"BT /F1 9 Tf {N(marginX)} {N(y)} Td ({EscapePdfWinAnsi(line)}) Tj ET");
                        y -= 12.5;
                    }
                    y -= 4;
                    break;
                }

                case PdfBlockKind.Bullet:
                {
                    var wrapped = WrapText(block.Text, 88);
                    cur.AppendLine("0.169 0.200 0.255 rg");
                    for (var i = 0; i < wrapped.Count; i++)
                    {
                        EnsureSpace(13);
                        var prefix = i == 0 ? "• " : "  ";
                        cur.AppendLine($"BT /F1 8.8 Tf {N(marginX + 6)} {N(y)} Td ({EscapePdfWinAnsi(prefix + wrapped[i])}) Tj ET");
                        y -= 12;
                    }
                    y -= 2;
                    break;
                }

                case PdfBlockKind.Muted:
                    EnsureSpace(14);
                    cur.AppendLine("0.357 0.396 0.459 rg");
                    cur.AppendLine($"BT /F3 8.5 Tf {N(marginX)} {N(y)} Td ({EscapePdfWinAnsi(block.Text)}) Tj ET");
                    y -= 14;
                    break;
            }
        }

        // Pie de página con numeración en todas las páginas
        for (var i = 0; i < pages.Count; i++)
        {
            var p = pages[i];
            p.AppendLine("0.863 0.890 0.925 RG 0.5 w");
            p.AppendLine($"{N(marginX)} 38 m {N(pageW - marginX)} 38 l S");
            p.AppendLine("0.357 0.396 0.459 rg");
            p.AppendLine($"BT /F1 7.5 Tf {N(marginX)} 25 Td ({EscapePdfWinAnsi(footerLeft)}) Tj ET");
            var pageNum = $"Página {i + 1} de {pages.Count}";
            p.AppendLine($"BT /F1 7.5 Tf {N(pageW - marginX - 58)} 25 Td ({EscapePdfWinAnsi(pageNum)}) Tj ET");
        }

        // Ensamblar objetos PDF 1.4 multi-página
        // 1: Catalog, 2: Pages, 3: F1 Helvetica, 4: F2 Helvetica-Bold, 5: F3 Helvetica-Oblique
        // 6..: parejas (PageObj, ContentObj)
        var pageObjNums = new List<int>();
        var objects = new List<string>
        {
            "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj",
            string.Empty, // placeholder para Pages (obj 2)
            "3 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >> endobj",
            "4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >> endobj",
            "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Oblique /Encoding /WinAnsiEncoding >> endobj"
        };

        foreach (var pageSb in pages)
        {
            var pageObjId = objects.Count + 1;
            var contentObjId = pageObjId + 1;
            pageObjNums.Add(pageObjId);

            var streamBytes = Encoding.Latin1.GetBytes(pageSb.ToString());
            objects.Add($"{pageObjId} 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 {pageW:0} {pageH:0}] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents {contentObjId} 0 R >> endobj");
            objects.Add($"{contentObjId} 0 obj << /Length {streamBytes.Length} >> stream\n{Encoding.Latin1.GetString(streamBytes)}endstream endobj");
        }

        var kids = string.Join(" ", pageObjNums.Select(n => $"{n} 0 R"));
        objects[1] = $"2 0 obj << /Type /Pages /Kids [{kids}] /Count {pages.Count} >> endobj";

        var pdf = new StringBuilder();
        pdf.AppendLine("%PDF-1.4");
        var offsets = new List<int>();
        foreach (var obj in objects)
        {
            offsets.Add(Encoding.Latin1.GetByteCount(pdf.ToString()));
            pdf.AppendLine(obj);
        }

        var xrefStart = Encoding.Latin1.GetByteCount(pdf.ToString());
        pdf.AppendLine($"xref\n0 {objects.Count + 1}");
        pdf.AppendLine("0000000000 65535 f ");
        foreach (var off in offsets) pdf.AppendLine($"{off:D10} 00000 n ");
        pdf.AppendLine($"trailer << /Size {objects.Count + 1} /Root 1 0 R >>");
        pdf.AppendLine($"startxref\n{xrefStart}\n%%EOF");
        return Encoding.Latin1.GetBytes(pdf.ToString());
    }

    private static List<string> WrapText(string input, int maxChars)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(input)) return result;

        foreach (var paragraph in input.Replace("\r\n", "\n").Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                result.Add(string.Empty);
                continue;
            }

            var line = new StringBuilder();
            foreach (var word in words)
            {
                if (line.Length == 0)
                {
                    line.Append(word);
                }
                else if (line.Length + 1 + word.Length <= maxChars)
                {
                    line.Append(' ').Append(word);
                }
                else
                {
                    result.Add(line.ToString());
                    line.Clear().Append(word);
                }
            }
            if (line.Length > 0) result.Add(line.ToString());
        }
        return result;
    }

    private static string EscapePdfWinAnsi(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            var mapped = ch switch
            {
                '→' => '>',
                '–' or '—' => '-',
                '“' or '”' => '"',
                '‘' or '’' => '\'',
                '•' => '\u0095', // WinAnsi bullet
                _ when ch >= 32 && ch <= 255 => ch,
                _ => ' '
            };
            if (mapped is '(' or ')' or '\\') sb.Append('\\');
            sb.Append(mapped);
        }
        return sb.ToString();
    }
}

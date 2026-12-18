using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class ReporteService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    IProyectoService proyectoService,
    IDocumentGenerator documentGenerator,
    TimeProvider timeProvider) : IReporteService
{
    public async Task<AyudaMemoriaDto> GetAyudaMemoriaJsonAsync(string cui, string tipo, CancellationToken ct = default)
    {
        var ficha = await proyectoService.GetFicha360Async(cui, ct);
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var tipoExp = tipo.Equals("rg", StringComparison.OrdinalIgnoreCase) ? "AMR" : "AME";
        var hashSeed = VerificationCodeGenerator.ComputeSha256Hex($"{cui}|{tipoExp}|{fechaCorte:yyyy-MM-dd}|{timeProvider.GetUtcNow().ToUnixTimeSeconds()}");
        var code = VerificationCodeGenerator.GenerateCode(tipoExp, hashSeed);

        return new AyudaMemoriaDto(
            code, tipoExp, fechaCorte, ficha.Resumen.Cui, ficha.Resumen.Nombre,
            ficha.Resumen.Uo, ficha.Resumen.Etapa, ficha.Resumen.Estado,
            ficha.LecturaIa.Resumen, ficha.LecturaIa.AccionesSugeridas,
            ficha.Riesgos, ficha.Hitos.Where(h => h.Estado != "Cumplido").ToList(), ficha.Compromisos);
    }

    public async Task<GeneratedFileResult> ExportAyudaMemoriaAsync(string cui, string tipo, string formato, CancellationToken ct = default)
    {
        var fmt = (formato ?? "pdf").Trim().ToLowerInvariant();
        if (fmt == "docx" && !currentUser.HasPermission(PermissionCodes.ReportesExportarBorradorWord))
            throw new ForbiddenAccessException("No cuenta con permiso para exportar Ayuda Memoria borrador en Word.", PermissionCodes.ReportesExportarBorradorWord);

        var data = await GetAyudaMemoriaJsonAsync(cui, tipo, ct);
        byte[] bytes;
        string contentType;
        string ext;
        string formatoCodigo;

        switch (fmt)
        {
            case "docx":
                bytes = documentGenerator.GenerateAyudaMemoriaDocx(data);
                contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                ext = "docx";
                formatoCodigo = "DOCX_BORRADOR";
                break;
            case "txt":
                bytes = documentGenerator.GenerateAyudaMemoriaTxt(data);
                contentType = "text/plain; charset=utf-8";
                ext = "txt";
                formatoCodigo = "TSV";
                break;
            default:
                bytes = documentGenerator.GenerateAyudaMemoriaPdf(data);
                contentType = "application/pdf";
                ext = "pdf";
                formatoCodigo = "PDF";
                break;
        }

        var hash = VerificationCodeGenerator.ComputeSha256Hex(bytes);
        var codigo = VerificationCodeGenerator.GenerateCode(data.Tipo, hash);

        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        var tipoExp = await db.TiposExportacion.FirstOrDefaultAsync(t => t.Codigo == data.Tipo, ct)
            ?? throw new NotFoundException("TipoExportacion", data.Tipo);
        var fmtEntity = await db.FormatosReporte.FirstOrDefaultAsync(f => f.Codigo == formatoCodigo, ct)
            ?? throw new NotFoundException("FormatoReporte", formatoCodigo);

        var plantilla = await db.PlantillasDocumento.FirstOrDefaultAsync(p => p.Codigo == data.Tipo && p.EsVigente, ct);
        if (plantilla is null)
        {
            plantilla = new Domain.Entities.Cfg.PlantillaDocumento
            {
                Codigo = data.Tipo,
                Nombre = $"Plantilla {data.Tipo}",
                VersionDocumento = 1,
                EstructuraJson = "{}",
                EsVigente = true
            };
            db.PlantillasDocumento.Add(plantilla);
            await db.SaveChangesAsync(ct);
        }

        db.GeneracionesAyudaMemoria.Add(new GeneracionAyudaMemoria
        {
            ProyectoGestionId = pg.ProyectoGestionId,
            PlantillaDocumentoId = plantilla.PlantillaDocumentoId,
            TipoExportacionId = tipoExp.TipoExportacionId,
            FormatoReporteId = fmtEntity.FormatoReporteId,
            CodigoVerificacion = codigo,
            HashSha256 = hash,
            FechaCorte = data.FechaCorte,
            UsuarioId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException()
        });
        await db.SaveChangesAsync(ct);

        return new GeneratedFileResult(bytes, contentType, $"AyudaMemoria_{data.Tipo}_{cui}_{codigo}.{ext}", codigo, hash);
    }

    public async Task<GeneratedFileResult> ExportReporteTabularAsync(string tipo, string formato, CancellationToken ct = default)
    {
        var t = (tipo ?? "cartera").Trim().ToLowerInvariant();
        if (t == "mira" && !currentUser.HasPermission(PermissionCodes.ReportesExportarMira))
            throw new ForbiddenAccessException("Solo UPP y Dirección Ejecutiva pueden exportar Cifras MIRA.", PermissionCodes.ReportesExportarMira);

        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var tipoCodigo = t switch { "riesgos" => "MRZ", "mira" => "MIR", _ => "CAR" };

        IReadOnlyList<string> headers;
        List<IReadOnlyList<string>> rows;

        if (tipoCodigo == "MRZ")
        {
            headers = ["Codigo", "CUI", "Proyecto", "UO", "Probabilidad", "Impacto", "Puntaje", "Nivel", "Estado", "Evento"];
            var risksQuery = db.Riesgos.AsNoTracking()
                .Include(r => r.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
                .Include(r => r.EscalaProbabilidad).Include(r => r.EscalaImpacto)
                .Include(r => r.NivelRiesgo).Include(r => r.EstadoRiesgo)
                .AsQueryable();

            if (!currentUser.HasGlobalScope)
            {
                if (currentUser.AllowedUnitIds.Count == 0)
                    risksQuery = risksQuery.Where(_ => false);
                else
                    risksQuery = risksQuery.Where(r => r.ProyectoGestion != null && currentUser.AllowedUnitIds.Contains(r.ProyectoGestion.UnidadOrganicaId));
            }

            var risks = await risksQuery
                .OrderByDescending(r => r.PuntajeCalculado)
                .ToListAsync(ct);
            rows = risks.Select(r => (IReadOnlyList<string>)[
                r.Codigo, r.ProyectoGestion?.Cui ?? "", r.ProyectoGestion?.NombreCorto ?? "",
                r.ProyectoGestion?.UnidadOrganica?.Codigo ?? "", r.EscalaProbabilidad?.Etiqueta ?? "",
                r.EscalaImpacto?.Etiqueta ?? "", r.PuntajeCalculado.ToString("0.000"),
                r.NivelRiesgo?.Codigo ?? "", r.EstadoRiesgo?.Descripcion ?? "", r.Evento
            ]).ToList();
        }
        else
        {
            headers = ["CUI", "NombreCorto", "UO", "TipoCartera", "Etapa", "Estado", "PIM", "Devengado", "FisicoPct", "ProgramadoPct", "Priorizacion"];
            var page = await proyectoService.GetProyectosAsync(new ProyectoFilterQuery(Page: 1, PageSize: 5000), ct);
            rows = page.Items.Select(p => (IReadOnlyList<string>)[
                p.Cui, p.Corto, p.Uo, p.TipoCartera, p.Etapa, p.Estado,
                p.Pim.ToString("0.00"), p.Dev.ToString("0.00"),
                p.Fis?.ToString("0.00") ?? "", p.Prog?.ToString("0.00") ?? "", p.Pri
            ]).ToList();
        }

        var fmt = (formato ?? "xlsx").Trim().ToLowerInvariant();
        byte[] bytes;
        string contentType;
        string ext;
        string fmtCodigo;

        switch (fmt)
        {
            case "csv":
                bytes = documentGenerator.GenerateDelimited(headers, rows, ',');
                contentType = "text/csv; charset=utf-8";
                ext = "csv";
                fmtCodigo = "CSV";
                break;
            case "tsv":
                bytes = documentGenerator.GenerateDelimited(headers, rows, '\t');
                contentType = "text/tab-separated-values; charset=utf-8";
                ext = "tsv";
                fmtCodigo = "TSV";
                break;
            default:
                bytes = documentGenerator.GenerateTabularXlsx(tipoCodigo, headers, rows);
                contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                ext = "xlsx";
                fmtCodigo = "XLSX";
                break;
        }

        var hash = VerificationCodeGenerator.ComputeSha256Hex(bytes);
        var codigo = VerificationCodeGenerator.GenerateCode(tipoCodigo, hash);

        var tipoExp = await db.TiposExportacion.FirstOrDefaultAsync(x => x.Codigo == tipoCodigo, ct)
            ?? throw new NotFoundException("TipoExportacion", tipoCodigo);
        var fmtEntity = await db.FormatosReporte.FirstOrDefaultAsync(x => x.Codigo == fmtCodigo, ct)
            ?? throw new NotFoundException("FormatoReporte", fmtCodigo);

        db.Exportaciones.Add(new Exportacion
        {
            CodigoVerificacion = codigo,
            TipoExportacionId = tipoExp.TipoExportacionId,
            Etiqueta = $"Exportación {tipoCodigo} ({rows.Count} filas)",
            FormatoReporteId = fmtEntity.FormatoReporteId,
            FiltrosJson = "{}",
            FilasExportadas = rows.Count,
            HashSha256 = hash,
            FechaCorte = fechaCorte,
            UnidadOrganicaId = currentUser.AllowedUnitIds.FirstOrDefault() is > 0 ? currentUser.AllowedUnitIds.First() : null,
            UsuarioId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException()
        });
        await db.SaveChangesAsync(ct);

        return new GeneratedFileResult(bytes, contentType, $"SIGEPIR_{tipoCodigo}_{fechaCorte:yyyyMMdd}_{codigo}.{ext}", codigo, hash);
    }

    public async Task<VerificacionDocumentoDto?> VerificarCodigoAsync(string codigo, CancellationToken ct = default)
    {
        var norm = (codigo ?? string.Empty).Trim().ToUpperInvariant();

        var am = await db.GeneracionesAyudaMemoria.AsNoTracking()
            .Include(g => g.TipoExportacion).Include(g => g.FormatoReporte).Include(g => g.Usuario)
            .FirstOrDefaultAsync(g => g.CodigoVerificacion == norm, ct);

        if (am is not null)
        {
            return new VerificacionDocumentoDto(
                am.CodigoVerificacion, am.TipoExportacion?.Descripcion ?? string.Empty,
                am.FormatoReporte?.Descripcion ?? string.Empty, am.HashSha256,
                am.FechaCorte, am.FechaCreacion, am.Usuario?.NombreCompleto ?? string.Empty, "Ayuda Memoria");
        }

        var exp = await db.Exportaciones.IgnoreQueryFilters().AsNoTracking()
            .Include(e => e.TipoExportacion).Include(e => e.FormatoReporte).Include(e => e.Usuario)
            .FirstOrDefaultAsync(e => e.CodigoVerificacion == norm, ct);

        if (exp is not null)
        {
            return new VerificacionDocumentoDto(
                exp.CodigoVerificacion, exp.TipoExportacion?.Descripcion ?? string.Empty,
                exp.FormatoReporte?.Descripcion ?? string.Empty, exp.HashSha256,
                exp.FechaCorte, exp.FechaCreacion, exp.Usuario?.NombreCompleto ?? string.Empty, exp.Etiqueta);
        }

        return null;
    }

    public async Task<PagedResult<ExportacionBitacoraDto>> GetBitacoraAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var expQuery = db.Exportaciones.AsNoTracking()
            .Include(e => e.TipoExportacion).Include(e => e.FormatoReporte).Include(e => e.Usuario)
            .AsQueryable();

        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return new PagedResult<ExportacionBitacoraDto>([], page, pageSize, 0);

            expQuery = expQuery.Where(e => e.UnidadOrganicaId.HasValue && currentUser.AllowedUnitIds.Contains(e.UnidadOrganicaId.Value));
        }

        var query = expQuery.OrderByDescending(e => e.FechaCreacion);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new ExportacionBitacoraDto(
                e.ExportacionId, e.CodigoVerificacion,
                e.TipoExportacion != null ? e.TipoExportacion.Descripcion : string.Empty,
                e.FormatoReporte != null ? e.FormatoReporte.Descripcion : string.Empty,
                e.Etiqueta, e.FilasExportadas, e.FechaCorte,
                e.Usuario != null ? e.Usuario.NombreCompleto : string.Empty,
                e.FechaCreacion))
            .ToListAsync(ct);

        return new PagedResult<ExportacionBitacoraDto>(items, page, pageSize, total);
    }

}

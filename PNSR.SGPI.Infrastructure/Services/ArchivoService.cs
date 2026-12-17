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

public sealed class ArchivoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    IFileStorage fileStorage,
    TimeProvider timeProvider) : IArchivoService
{
    public async Task<ArchivoMetadataDto> UploadAsync(
        Stream content, string fileName, string mimeType, string entidadTipo, long entidadId, string tipoEvidenciaCodigo, CancellationToken ct = default)
    {
        var maxMb = Math.Clamp(await parameterCache.GetIntAsync("archivos.tamano_max_mb", 5, ct), 1, 5);
        var mimeJson = await parameterCache.GetStringAsync("archivos.mime_permitidos", "[]", ct);
        var allowedMimes = JsonSerializer.Deserialize<List<string>>(mimeJson) ?? [];

        if (allowedMimes.Count > 0 && !allowedMimes.Contains(mimeType, StringComparer.OrdinalIgnoreCase))
            throw new DomainRuleException("MIME_NO_PERMITIDO", $"El tipo de archivo '{mimeType}' no está permitido.");

        using var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, ct);
        var bytes = buffered.ToArray();
        if (bytes.LongLength == 0 || bytes.LongLength > maxMb * 1024L * 1024L)
            throw new DomainRuleException("ARCHIVO_TAMANO_INVALIDO", $"El archivo debe medir entre 1 byte y {maxMb} MB.");

        if (!HasValidMagicBytes(bytes, mimeType))
            throw new DomainRuleException("ARCHIVO_FIRMA_INVALIDA", "La firma binaria (magic bytes) del archivo no corresponde al tipo MIME declarado.");

        await EnsureEntityAccessAsync(entidadTipo, entidadId, ct);

        buffered.Position = 0;
        var tipoEv = await db.TiposEvidencia.FirstOrDefaultAsync(t => t.Codigo == tipoEvidenciaCodigo, ct)
            ?? await db.TiposEvidencia.FirstAsync(t => t.Codigo == "OTRO", ct);

        var stored = await fileStorage.UploadAsync(buffered, fileName, mimeType, $"{entidadTipo}/{entidadId}", ct);

        var entity = new Archivo
        {
            Proveedor = fileStorage.ProviderName,
            DriveFileId = stored.DriveFileId,
            DriveRuta = stored.DriveRuta,
            NombreOriginal = Path.GetFileName(fileName),
            TipoMime = mimeType,
            TamanoBytes = stored.TamanoBytes,
            HashSha256 = stored.HashSha256,
            EntidadTipo = entidadTipo,
            EntidadId = entidadId,
            TipoEvidenciaId = tipoEv.TipoEvidenciaId,
            EstadoEscaneo = "LIMPIO",
            EstadoVerificacion = "OK",
            FechaVerificacion = timeProvider.GetUtcNow(),
            UsuarioId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException()
        };

        db.Archivos.Add(entity);
        await db.SaveChangesAsync(ct);

        return new ArchivoMetadataDto(
            entity.ArchivoId, entity.DriveFileId, entity.NombreOriginal, entity.TipoMime,
            entity.TamanoBytes, entity.HashSha256, entity.EstadoEscaneo, entity.EstadoVerificacion);
    }

    public async Task<(Stream Content, string MimeType, string FileName)?> DownloadAsync(long archivoId, CancellationToken ct = default)
    {
        var entity = await db.Archivos.AsNoTracking().FirstOrDefaultAsync(a => a.ArchivoId == archivoId, ct);
        if (entity is null) return null;

        await EnsureEntityAccessAsync(entity.EntidadTipo, entity.EntidadId, ct);

        var stream = await fileStorage.DownloadAsync(entity.DriveFileId, ct);
        if (stream is null) return null;

        return (stream, entity.TipoMime, entity.NombreOriginal);
    }

    private async Task EnsureEntityAccessAsync(string entidadTipo, long entidadId, CancellationToken ct)
    {
        if (currentUser.HasGlobalScope)
            return;

        var tipo = (entidadTipo ?? string.Empty).Trim().ToUpperInvariant();
        long? unitId = tipo switch
        {
            "PROYECTO" or "PROYECTO_GESTION" or "PROYECTOGESTION" => await db.ProyectoGestiones.AsNoTracking()
                .Where(p => p.ProyectoGestionId == entidadId).Select(p => (long?)p.UnidadOrganicaId).FirstOrDefaultAsync(ct),
            "SEGUIMIENTO" or "SEGUIMIENTO_SEMANAL" => await db.SeguimientosSemanales.AsNoTracking()
                .Where(s => s.SeguimientoSemanalId == entidadId).Select(s => s.ProyectoGestion != null ? (long?)s.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            "RIESGO" => await db.Riesgos.AsNoTracking()
                .Where(r => r.RiesgoId == entidadId).Select(r => r.ProyectoGestion != null ? (long?)r.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            "PLAN_ACCION" or "PLANACCION" => await db.PlanAcciones.AsNoTracking()
                .Where(a => a.PlanAccionId == entidadId).Select(a => a.Riesgo != null && a.Riesgo.ProyectoGestion != null ? (long?)a.Riesgo.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            "COMPROMISO" => await db.Compromisos.AsNoTracking()
                .Where(c => c.CompromisoId == entidadId).Select(c => c.ProyectoGestion != null ? (long?)c.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            "PRIORIZACION" => await db.Priorizaciones.AsNoTracking()
                .Where(p => p.PriorizacionId == entidadId).Select(p => p.ProyectoGestion != null ? (long?)p.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            "DESTRABE" or "OBRA_PARALIZADA" => await db.DestrabeFichas.AsNoTracking()
                .Where(d => d.DestrabeFichaId == entidadId).Select(d => d.ProyectoGestion != null ? (long?)d.ProyectoGestion.UnidadOrganicaId : null).FirstOrDefaultAsync(ct),
            _ => null
        };

        if (unitId.HasValue && !currentUser.AllowedUnitIds.Contains(unitId.Value))
            throw new ForbiddenAccessException("No tiene acceso al archivo solicitado por alcance de unidad orgánica.");
    }

    public async Task<int> VerifyPendingFilesAsync(CancellationToken ct = default)
    {
        var files = await db.Archivos.Where(a => a.Activo).ToListAsync(ct);
        var checkedCount = 0;
        foreach (var f in files)
        {
            var res = await fileStorage.VerifyIntegrityAsync(f.DriveFileId, f.HashSha256, ct);
            f.EstadoVerificacion = res.EstadoVerificacion;
            f.FechaVerificacion = timeProvider.GetUtcNow();
            checkedCount++;
        }
        await db.SaveChangesAsync(ct);
        return checkedCount;
    }


    internal static bool HasValidMagicBytes(ReadOnlySpan<byte> data, string mimeType)
    {
        var mime = (mimeType ?? string.Empty).Trim().ToLowerInvariant();
        if (mime == "application/pdf")
            return data.Length >= 4 && data[0] == 0x25 && data[1] == 0x50 && data[2] == 0x44 && data[3] == 0x46; // %PDF
        if (mime == "image/png")
            return data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47; // PNG
        if (mime is "image/jpeg" or "image/jpg")
            return data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF; // JPEG
        if (mime.Contains("officedocument") || mime == "application/zip")
            return data.Length >= 4 && data[0] == 0x50 && data[1] == 0x4B && data[2] == 0x03 && data[3] == 0x04; // PK..
        return true;
    }
}

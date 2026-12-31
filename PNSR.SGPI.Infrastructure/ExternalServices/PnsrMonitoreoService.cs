using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Servicio de monitoreo nacional basado únicamente en SSP-MVCS, enriquecido con riesgos activos 5x5,
/// alertas críticas, priorización, compromisos (Compromiso/Contingencia) y obras paralizadas (en desarrollo).
///
/// Arquitectura de rendimiento:
/// - Caché L1 en RAM: respuesta JSON pre-serializada en byte[] UTF-8 + ETag (0 DeepClone, < 15 ms).
/// - Caché L2 en SQL Server ([Ext].[CacheSspMonitoreoRaw]): snapshot crudo comprimido GZip que sobrevive reinicios.
/// - Refresco asíncrono en background (Stale-While-Revalidate) cada MonitoreoRefreshMinutes (default 10 min).
/// - Invalidación inmediata (0 s) de datos locales mediante IPnsrMonitoreoCacheInvalidator al guardar cambios.
/// </summary>
public sealed class PnsrMonitoreoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    ISspMonitoreoClient sspMonitoreoClient,
    IServiceScopeFactory scopeFactory,
    IMemoryCache memoryCache,
    IParameterCache parameterCache,
    IPnsrMonitoreoCacheInvalidator cacheInvalidator,
    IOptions<SspOptions> sspOptionsAccessor,
    RiskScoringService riskScoringService,
    TimeProvider timeProvider,
    ILogger<PnsrMonitoreoService> logger) : IPnsrMonitoreoService
{
    private const string SspIdToMetaCacheKey = "pnsr:ssp:idproyecto_to_meta";
    private sealed record SspIdMeta(string Cui, string? Depa, string? Prov, string? Dist, string? UbigeoRaw);
    private sealed record ParsedUbigeoInfo(
        string? Departamento,
        string? Provincia,
        string? Distrito,
        string? Ccpp,
        IReadOnlyList<string> CcppLista,
        string? Fuente);
    private const int SspInternalFetchPageSize = 500;
    private const int SspParallelBatchPages = 2;
    private const int SspInternalMaxPages = 40;
    private static readonly TimeSpan SspFetchOverallTimeout = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan L1PreSerializedTtl = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan L1RawSspTtl = TimeSpan.FromHours(12);
    private static readonly JsonSerializerOptions CompactJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private static readonly ConcurrentDictionary<string, SemaphoreSlim> SspPageLocks = new();
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> EnrichmentSnapshotLocks = new();
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> PreSerializedLocks = new();
    private static readonly ConcurrentDictionary<string, byte> BackgroundRefreshesInFlight = new();

    private sealed record CachedSspPayload(
        IReadOnlyList<JsonObject> Rows,
        string HashSha256,
        DateTimeOffset FetchedAtUtc,
        string DataSource);

    private sealed record CachedPreSerializedPayload(
        byte[] JsonBytes,
        string ETag,
        DateTimeOffset SspUpdatedAtUtc,
        int TotalCount);

    private TimeSpan GetSspFreshTtl()
    {
        var mins = Math.Clamp(sspOptionsAccessor.Value.MonitoreoRefreshMinutes, 1, 120);
        return TimeSpan.FromMinutes(mins);
    }

    public async Task WarmupCarteraNacionalAsync(CancellationToken ct = default)
    {
        try
        {
            var payload = await GetOrLoadSspPayloadAsync(
                SspSeccionTipo.DatosGeneralesUbicacion,
                idProyecto: null,
                bypassCache: false,
                ct);

            logger.LogInformation(
                "PnsrMonitoreoService: precalentamiento completado ({Count} proyectos tipo=1, fuente={Source}, actualizado={UpdatedAt:O}).",
                payload.Rows.Count, payload.DataSource, payload.FetchedAtUtc);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "PnsrMonitoreoService: precalentamiento diferido; se cargará bajo demanda.");
        }
    }

    public async Task RefreshCarteraNacionalAsync(int tipo = 1, CancellationToken ct = default)
    {
        if (tipo is < 1 or > 10) return;

        var seccion = (SspSeccionTipo)tipo;
        var cacheKey = $"pnsr:ssp:raw:t={tipo}:all";

        if (!BackgroundRefreshesInFlight.TryAdd(cacheKey, 0))
            return;

        try
        {
            using var timeoutCts = new CancellationTokenSource(SspFetchOverallTimeout);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

            var fetched = await FetchAllSspRowsAsync(sspMonitoreoClient, seccion, idProyecto: null, linkedCts.Token);
            if (fetched.Count == 0)
            {
                logger.LogWarning("PnsrMonitoreoService: refresco periódico tipo={Tipo} devolvió 0 filas; se conserva snapshot previo.", tipo);
                return;
            }

            var now = timeProvider.GetUtcNow();
            var (gzipBytes, hash) = CompressAndHashRows(fetched);

            await PersistL2SnapshotAsync((byte)tipo, gzipBytes, fetched.Count, hash, now, linkedCts.Token);

            var payload = new CachedSspPayload(fetched, hash, now, "SSP_LIVE");
            memoryCache.Set(cacheKey, payload, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = L1RawSspTtl
            });

            logger.LogInformation(
                "PnsrMonitoreoService: refresco periódico tipo={Tipo} completado ({Count} filas, hash={Hash}, gzip={GzipKb} KB).",
                tipo, fetched.Count, hash[..12], gzipBytes.Length / 1024);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "PnsrMonitoreoService: error en refresco periódico tipo={Tipo}; se mantiene snapshot en caché.", tipo);
        }
        finally
        {
            BackgroundRefreshesInFlight.TryRemove(cacheKey, out _);
        }
    }

    public async Task<PnsrMonitoreoRawResult> GetMonitoreoSspEnriquecidoRawAsync(
        int tipo = 1,
        int? idProyecto = null,
        PnsrMonitoreoFilter? filter = null,
        CancellationToken ct = default)
    {
        if (tipo is < 1 or > 10)
            throw new DomainRuleException("TIPO_SECCION_INVALIDO", "El parámetro 'tipo' debe estar entre 1 y 10.");

        var swTotal = Stopwatch.StartNew();
        var opts = filter ?? new PnsrMonitoreoFilter();
        var incluirDetalle = opts.IncluirDetalle ?? idProyecto.HasValue;
        var soloActivos = opts.SoloActivos ?? !idProyecto.HasValue;
        var hasFilters = HasActiveFilters(opts);

        // 1. Obtener payload SSP (L1 RAM -> L2 SQL Server -> SSP Live)
        var sspPayload = await GetOrLoadSspPayloadAsync((SspSeccionTipo)tipo, idProyecto, opts.BypassCache, ct);
        var scopeKey = GetCurrentScopeKey();
        var localVersion = cacheInvalidator.LocalEnrichmentVersion;

        // 2. Ruta ultrarrápida (L1 pre-serializada en byte[] UTF-8): para carga nacional sin filtros
        if (!idProyecto.HasValue && !hasFilters && !opts.BypassCache)
        {
            var preKey = $"pnsr:monitoreo:bytes:t={tipo}:scope={scopeKey}:det={(incluirDetalle ? 1 : 0)}:act={(soloActivos ? 1 : 0)}:ssp={sspPayload.HashSha256[..16]}:loc={localVersion}";

            if (memoryCache.TryGetValue(preKey, out CachedPreSerializedPayload? cachedBytes) && cachedBytes is not null)
            {
                swTotal.Stop();
                return new PnsrMonitoreoRawResult(
                    JsonBytes: cachedBytes.JsonBytes,
                    ETag: cachedBytes.ETag,
                    DataSource: "MEMORY_L1",
                    SspUpdatedAtUtc: cachedBytes.SspUpdatedAtUtc,
                    TotalCount: cachedBytes.TotalCount,
                    ElapsedMs: swTotal.ElapsedMilliseconds);
            }

            var gate = PreSerializedLocks.GetOrAdd(preKey, static _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(ct);
            try
            {
                if (memoryCache.TryGetValue(preKey, out cachedBytes) && cachedBytes is not null)
                {
                    swTotal.Stop();
                    return new PnsrMonitoreoRawResult(
                        JsonBytes: cachedBytes.JsonBytes,
                        ETag: cachedBytes.ETag,
                        DataSource: "MEMORY_L1",
                        SspUpdatedAtUtc: cachedBytes.SspUpdatedAtUtc,
                        TotalCount: cachedBytes.TotalCount,
                        ElapsedMs: swTotal.ElapsedMilliseconds);
                }

                var enrichedList = await EnrichRowsAsync(sspPayload.Rows, sspPayload.FetchedAtUtc, opts, incluirDetalle, soloActivos, scopeKey, localVersion, ct);
                var envelope = new SspApiResponse<IReadOnlyList<JsonObject>>(true, "OK", enrichedList, null);
                var bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, CompactJsonOptions);
                var etag = BuildWeakETag(tipo, scopeKey, incluirDetalle, soloActivos, sspPayload.HashSha256, localVersion, enrichedList.Count);

                var entry = new CachedPreSerializedPayload(bytes, etag, sspPayload.FetchedAtUtc, enrichedList.Count);
                if (enrichedList.Count > 0 || sspPayload.Rows.Count == 0)
                {
                    memoryCache.Set(preKey, entry, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = L1PreSerializedTtl
                    });
                }

                swTotal.Stop();
                logger.LogInformation(
                    "PnsrMonitoreoService: L1 pre-serializado generado tipo={Tipo} ({Count} filas, {SizeKb} KB) en {TotalMs} ms (fuente={Source}).",
                    tipo, enrichedList.Count, bytes.Length / 1024, swTotal.ElapsedMilliseconds, sspPayload.DataSource);

                return new PnsrMonitoreoRawResult(
                    JsonBytes: bytes,
                    ETag: etag,
                    DataSource: sspPayload.DataSource,
                    SspUpdatedAtUtc: sspPayload.FetchedAtUtc,
                    TotalCount: enrichedList.Count,
                    ElapsedMs: swTotal.ElapsedMilliseconds);
            }
            finally
            {
                gate.Release();
            }
        }

        // 3. Ruta con filtros o proyecto puntual (idProyecto)
        var filteredRows = await EnrichRowsAsync(sspPayload.Rows, sspPayload.FetchedAtUtc, opts, incluirDetalle, soloActivos, scopeKey, localVersion, ct);
        var filteredEnvelope = new SspApiResponse<IReadOnlyList<JsonObject>>(true, "OK", filteredRows, null);
        var filteredBytes = JsonSerializer.SerializeToUtf8Bytes(filteredEnvelope, CompactJsonOptions);
        var filteredEtag = ComputeShortETagFromBytes(filteredBytes);

        swTotal.Stop();
        logger.LogInformation(
            "PnsrMonitoreoService: consulta filtrada/puntual tipo={Tipo} idProyecto={IdProyecto} -> {OutCount}/{RawCount} filas en {TotalMs} ms (fuente={Source}).",
            tipo, idProyecto, filteredRows.Count, sspPayload.Rows.Count, swTotal.ElapsedMilliseconds, sspPayload.DataSource);

        return new PnsrMonitoreoRawResult(
            JsonBytes: filteredBytes,
            ETag: filteredEtag,
            DataSource: sspPayload.DataSource,
            SspUpdatedAtUtc: sspPayload.FetchedAtUtc,
            TotalCount: filteredRows.Count,
            ElapsedMs: swTotal.ElapsedMilliseconds);
    }

    public async Task<SspApiResponse<IReadOnlyList<JsonObject>>> GetMonitoreoSspEnriquecidoAsync(
        int tipo = 1,
        int? idProyecto = null,
        PnsrMonitoreoFilter? filter = null,
        CancellationToken ct = default)
    {
        if (tipo is < 1 or > 10)
            throw new DomainRuleException("TIPO_SECCION_INVALIDO", "El parámetro 'tipo' debe estar entre 1 y 10.");

        var opts = filter ?? new PnsrMonitoreoFilter();
        var incluirDetalle = opts.IncluirDetalle ?? idProyecto.HasValue;
        var soloActivos = opts.SoloActivos ?? !idProyecto.HasValue;
        var sspPayload = await GetOrLoadSspPayloadAsync((SspSeccionTipo)tipo, idProyecto, opts.BypassCache, ct);
        var scopeKey = GetCurrentScopeKey();
        var localVersion = cacheInvalidator.LocalEnrichmentVersion;

        var enriched = await EnrichRowsAsync(sspPayload.Rows, sspPayload.FetchedAtUtc, opts, incluirDetalle, soloActivos, scopeKey, localVersion, ct);
        return new SspApiResponse<IReadOnlyList<JsonObject>>(true, "OK", enriched, null);
    }

    private async Task<List<JsonObject>> EnrichRowsAsync(
        IReadOnlyList<JsonObject> rawRows,
        DateTimeOffset sspUpdatedAtUtc,
        PnsrMonitoreoFilter opts,
        bool incluirDetalle,
        bool soloActivos,
        string scopeKey,
        long localVersion,
        CancellationToken ct)
    {
        if (rawRows.Count == 0)
            return [];

        var idToMetaMap = memoryCache.GetOrCreate(SspIdToMetaCacheKey, entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromHours(4);
            return new ConcurrentDictionary<int, SspIdMeta>();
        })!;

        var firstHasCui = TryReadStringNode(rawRows[0], "codigoUnificado") is not null;
        if (!firstHasCui && idToMetaMap.IsEmpty)
        {
            var tipo1Payload = await GetOrLoadSspPayloadAsync(SspSeccionTipo.DatosGeneralesUbicacion, idProyecto: null, bypassCache: false, ct);
            PopulateIdMetaMap(tipo1Payload.Rows, idToMetaMap);
        }

        var rowCuis = new string?[rawRows.Count];
        var rowMetas = new SspIdMeta?[rawRows.Count];
        for (var i = 0; i < rawRows.Count; i++)
        {
            var obj = rawRows[i];
            var cui = TryReadStringNode(obj, "codigoUnificado");
            var idPry = TryReadIntNode(obj, "idProyecto");

            if (!string.IsNullOrWhiteSpace(cui))
            {
                cui = cui.Trim();
                var meta = new SspIdMeta(
                    cui,
                    TryReadStringNode(obj, "depa") ?? TryReadStringNode(obj, "departamento"),
                    TryReadStringNode(obj, "prov") ?? TryReadStringNode(obj, "provincia"),
                    TryReadStringNode(obj, "dist") ?? TryReadStringNode(obj, "distrito"),
                    TryReadStringNode(obj, "ubigeo"));
                if (idPry.HasValue)
                    idToMetaMap[idPry.Value] = meta;
                rowMetas[i] = meta;
            }
            else if (idPry.HasValue && idToMetaMap.TryGetValue(idPry.Value, out var cachedMeta))
            {
                cui = cachedMeta.Cui;
                rowMetas[i] = cachedMeta;
            }

            rowCuis[i] = cui;
        }

        var enrichmentByCui = await GetCachedLocalEnrichmentSnapshotAsync(scopeKey, localVersion, opts.BypassCache, ct);

        var ubigeoFilter = ExtractDigits(opts.Ubigeo);
        var depFilter = NormalizeText(opts.Departamento);
        var provFilter = NormalizeText(opts.Provincia);
        var distFilter = NormalizeText(opts.Distrito);
        var riskFilter = NormalizeText(opts.NivelRiesgo);
        var tipoCompFilter = NormalizeText(opts.TipoCompromiso);
        var hasUbigeoFilter = ubigeoFilter.Length > 0;
        var hasDepFilter = depFilter.Length > 0;
        var hasProvFilter = provFilter.Length > 0;
        var hasDistFilter = distFilter.Length > 0;
        var hasRiskFilter = riskFilter.Length > 0;
        var hasTipoCompFilter = tipoCompFilter.Length > 0;

        var applyActiveFilter = soloActivos && enrichmentByCui.Count > 0;
        var peruTimeZone = ResolvePeruTimeZone(sspOptionsAccessor.Value.SyncTimeZoneId);
        var sspSourceStamp = FormatSourceTimestamp(sspUpdatedAtUtc, peruTimeZone);
        var enriched = new List<JsonObject>(applyActiveFilter ? enrichmentByCui.Count : rawRows.Count);
        for (var i = 0; i < rawRows.Count; i++)
        {
            var cachedRow = rawRows[i];
            var cui = rowCuis[i];
            var rowMeta = rowMetas[i];
            var info = !string.IsNullOrWhiteSpace(cui) && enrichmentByCui.TryGetValue(cui, out var found)
                ? found
                : null;

            if (applyActiveFilter && info is null) continue;

            var ubigeoInfo = ParseUbigeo(
                TryReadStringNode(cachedRow, "ubigeo") ?? rowMeta?.UbigeoRaw,
                info?.FallbackUbigeo6);

            if (hasUbigeoFilter && !MatchesUbigeo(ubigeoInfo, ubigeoFilter)) continue;
            if (hasDepFilter && !MatchesLocation(cachedRow, rowMeta?.Depa, "depa", "departamento", depFilter)) continue;
            if (hasProvFilter && !MatchesLocation(cachedRow, rowMeta?.Prov, "prov", "provincia", provFilter)) continue;
            if (hasDistFilter && !MatchesLocation(cachedRow, rowMeta?.Dist, "dist", "distrito", distFilter)) continue;

            if (opts.SoloPriorizados == true && (info is null || !info.EsPriorizado)) continue;
            if (hasTipoCompFilter && (info is null || !MatchesTipoCompromiso(info, tipoCompFilter))) continue;
            if (opts.SoloConRiesgos == true && (info is null || info.RiesgosTotalActivos == 0)) continue;
            if (opts.SoloConCompromisosPendientes == true
                && (info is null || (info.CompromisosPendientes + info.CompromisosEnCurso + info.CompromisosVencidos) == 0)) continue;
            if (opts.SoloParalizadas == true && (info is null || !info.EsParalizada)) continue;

            if (hasRiskFilter && !MatchesRiskLevel(info?.NivelRiesgo ?? "Sin riesgos registrados", riskFilter)) continue;

            var row = (JsonObject)cachedRow.DeepClone();

            row["ubigeoDistrito"] = ubigeoInfo.Distrito;
            row["ubigeoProyecto"] = BuildUbigeoNode(ubigeoInfo);
            row["estadoProyecto"] = info?.EstadoProyecto;
            row["unidadPnsr"] = info?.UnidadPnsr;
            row["unidadPnsrNombre"] = info?.UnidadPnsrNombre;
            row["beneficiarios"] = info?.Beneficiarios;
            row["avanceFisico"] = info?.AvanceFisico;
            row["montoInversion"] = info?.MontoInversion;
            row["montoEjecutado"] = info?.MontoEjecutado;
            row["riesgo"] = BuildRiesgoNode(info, incluirDetalle);
            row["priorizado"] = BuildPriorizadoNode(info);
            row["compromisos"] = BuildCompromisosNode(info, incluirDetalle);
            row["obrasParalizadas"] = BuildObrasParalizadasNode(info, incluirDetalle);
            row["actualizacion"] = BuildActualizacionNode(sspUpdatedAtUtc, sspSourceStamp, info, peruTimeZone);

            enriched.Add(row);
        }

        return enriched;
    }

    private async Task<CachedSspPayload> GetOrLoadSspPayloadAsync(
        SspSeccionTipo tipo,
        int? idProyecto,
        bool bypassCache,
        CancellationToken ct)
    {
        // Respetar política anti-saturación SSP: si AllowGeovisorBypassCache es false,
        // el Geovisor nunca puede forzar llamadas en vivo fuera de las ventanas 06:00 y 13:20.
        var effectiveBypass = bypassCache && sspOptionsAccessor.Value.AllowGeovisorBypassCache;

        // Si solicitan un proyecto puntual de tipo=1, resolverlo desde el snapshot nacional en caché (0 llamadas a SSP)
        if (idProyecto.HasValue && tipo == SspSeccionTipo.DatosGeneralesUbicacion && !effectiveBypass)
        {
            var national = await GetOrLoadSspPayloadAsync(tipo, idProyecto: null, bypassCache: false, ct);
            var matched = national.Rows
                .Where(r => TryReadIntNode(r, "idProyecto") == idProyecto.Value)
                .ToList();
            return new CachedSspPayload(matched, national.HashSha256, national.FetchedAtUtc, national.DataSource);
        }

        var cacheKey = idProyecto.HasValue
            ? $"pnsr:ssp:raw:t={(int)tipo}:id={idProyecto.Value}"
            : $"pnsr:ssp:raw:t={(int)tipo}:all";

        // 1. Caché L1 en RAM (sin disparar refrescos fuera de las ventanas 06:00 y 13:20)
        if (!effectiveBypass && memoryCache.TryGetValue(cacheKey, out CachedSspPayload? cached) && cached is not null)
        {
            return cached with { DataSource = "MEMORY_L1" };
        }

        var gate = SspPageLocks.GetOrAdd(cacheKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (!effectiveBypass && memoryCache.TryGetValue(cacheKey, out cached) && cached is not null)
                return cached with { DataSource = "MEMORY_L1" };

            // 2. Caché L2 persistente en SQL Server (sobrevive reinicios de IIS sin llamar al SSP)
            if (!effectiveBypass && !idProyecto.HasValue)
            {
                var l2 = await TryLoadL2SnapshotAsync((byte)tipo, ct);
                if (l2 is not null)
                {
                    memoryCache.Set(cacheKey, l2, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = L1RawSspTtl
                    });

                    return l2;
                }
            }

            // 3. Descarga directa desde SSP-MVCS (solo si la caché L2 está vacía por primera vez o bypass habilitado)
            using var fetchCts = new CancellationTokenSource(SspFetchOverallTimeout);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, fetchCts.Token);

            var fetched = await FetchAllSspRowsAsync(sspMonitoreoClient, tipo, idProyecto, linkedCts.Token);
            var fetchedAt = timeProvider.GetUtcNow();
            var (gzipBytes, hash) = CompressAndHashRows(fetched);

            if (!idProyecto.HasValue && fetched.Count > 0)
            {
                await PersistL2SnapshotAsync((byte)tipo, gzipBytes, fetched.Count, hash, fetchedAt, CancellationToken.None);
            }

            var livePayload = new CachedSspPayload(fetched, hash, fetchedAt, "SSP_LIVE");
            memoryCache.Set(cacheKey, livePayload, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = L1RawSspTtl
            });

            return livePayload;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<CachedSspPayload?> TryLoadL2SnapshotAsync(byte tipoSeccion, CancellationToken ct)
    {
        try
        {
            var row = await db.CacheSspMonitoreoRaw.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TipoSeccion == tipoSeccion, ct);

            if (row is null || row.PayloadGzip.Length == 0)
                return null;

            var sw = Stopwatch.StartNew();
            var rows = DecompressRows(row.PayloadGzip);
            sw.Stop();

            logger.LogInformation(
                "PnsrMonitoreoService: snapshot L2 SQL cargado para tipo={Tipo} ({Count} filas, {GzipKb} KB) en {Ms} ms.",
                tipoSeccion, rows.Count, row.PayloadGzip.Length / 1024, sw.ElapsedMilliseconds);

            return new CachedSspPayload(rows, row.HashSha256.Trim(), row.FechaActualizacionUtc, "SQL_L2");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "PnsrMonitoreoService: no se pudo leer caché L2 SQL para tipo={Tipo}; se usará SSP directo.", tipoSeccion);
            return null;
        }
    }

    private async Task PersistL2SnapshotAsync(
        byte tipoSeccion,
        byte[] payloadGzip,
        int totalRegistros,
        string hashSha256,
        DateTimeOffset updatedAtUtc,
        CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var scopedDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var existing = await scopedDb.CacheSspMonitoreoRaw
                .FirstOrDefaultAsync(x => x.TipoSeccion == tipoSeccion, ct);

            if (existing is null)
            {
                scopedDb.CacheSspMonitoreoRaw.Add(new CacheSspMonitoreoRaw
                {
                    TipoSeccion = tipoSeccion,
                    PayloadGzip = payloadGzip,
                    TotalRegistros = totalRegistros,
                    HashSha256 = hashSha256,
                    FechaActualizacionUtc = updatedAtUtc
                });
            }
            else
            {
                existing.PayloadGzip = payloadGzip;
                existing.TotalRegistros = totalRegistros;
                existing.HashSha256 = hashSha256;
                existing.FechaActualizacionUtc = updatedAtUtc;
            }

            await scopedDb.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "PnsrMonitoreoService: no se pudo persistir caché L2 SQL para tipo={Tipo} (se mantiene en RAM L1).", tipoSeccion);
        }
    }

    private void TriggerBackgroundSspRefresh(string cacheKey, SspSeccionTipo tipo, int? idProyecto)
    {
        if (!BackgroundRefreshesInFlight.TryAdd(cacheKey, 0))
            return;

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var client = scope.ServiceProvider.GetRequiredService<ISspMonitoreoClient>();
                using var timeoutCts = new CancellationTokenSource(SspFetchOverallTimeout);

                var fetched = await FetchAllSspRowsAsync(client, tipo, idProyecto, timeoutCts.Token);
                if (fetched.Count == 0) return;

                var fetchedAt = timeProvider.GetUtcNow();
                var (gzipBytes, hash) = CompressAndHashRows(fetched);

                if (!idProyecto.HasValue)
                    await PersistL2SnapshotAsync((byte)tipo, gzipBytes, fetched.Count, hash, fetchedAt, CancellationToken.None);

                memoryCache.Set(cacheKey, new CachedSspPayload(fetched, hash, fetchedAt, "SSP_LIVE"), new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = L1RawSspTtl
                });

                logger.LogInformation(
                    "PnsrMonitoreoService: refresco en segundo plano completado para {CacheKey} ({Count} filas).",
                    cacheKey, fetched.Count);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "PnsrMonitoreoService: error en refresco en segundo plano para {CacheKey}.", cacheKey);
            }
            finally
            {
                BackgroundRefreshesInFlight.TryRemove(cacheKey, out _);
            }
        });
    }

    private async Task<IReadOnlyList<JsonObject>> FetchAllSspRowsAsync(
        ISspMonitoreoClient client,
        SspSeccionTipo tipo,
        int? idProyecto,
        CancellationToken ct)
    {
        if (idProyecto.HasValue)
        {
            return await client.ConsultarSeccionAsync<JsonObject>(
                tipo, idProyecto, pageNumber: null, pageSize: null, ct);
        }

        var sw = Stopwatch.StartNew();
        var allRows = new List<JsonObject>(2000);
        var seenProjectIds = new HashSet<int>();
        var isOneToMany = tipo is SspSeccionTipo.Adelantos or SspSeccionTipo.CartasFianza or SspSeccionTipo.Valorizaciones;

        var page1 = await client.ConsultarSeccionAsync<JsonObject>(
            tipo, idProyecto: null, pageNumber: 1, pageSize: SspInternalFetchPageSize, ct);

        if (page1.Count == 0)
            return allRows;

        var p1Distinct = AppendAndCountDistinctProjects(page1, allRows, seenProjectIds);
        var reachedEnd = isOneToMany
            ? (p1Distinct > 0 ? p1Distinct < SspInternalFetchPageSize : page1.Count < SspInternalFetchPageSize)
            : page1.Count < SspInternalFetchPageSize;

        var pagesFetched = 1;
        var nextPage = 2;

        while (!reachedEnd && nextPage <= SspInternalMaxPages)
        {
            ct.ThrowIfCancellationRequested();

            var batchCount = Math.Min(SspParallelBatchPages, SspInternalMaxPages - nextPage + 1);
            var tasks = new Task<IReadOnlyList<JsonObject>>[batchCount];
            for (var i = 0; i < batchCount; i++)
            {
                var p = nextPage + i;
                tasks[i] = client.ConsultarSeccionAsync<JsonObject>(
                    tipo, idProyecto: null, pageNumber: p, pageSize: SspInternalFetchPageSize, ct);
            }

            var results = await Task.WhenAll(tasks);

            for (var i = 0; i < results.Length; i++)
            {
                var pageNum = nextPage + i;
                var batch = results[i];
                pagesFetched++;

                if (batch.Count == 0)
                {
                    reachedEnd = true;
                    break;
                }

                var pageIds = new HashSet<int>();
                var newIds = 0;
                foreach (var row in batch)
                {
                    var pid = TryReadIntNode(row, "idProyecto");
                    if (pid.HasValue && pageIds.Add(pid.Value) && !seenProjectIds.Contains(pid.Value))
                        newIds++;
                }

                if (pageIds.Count > 0 && newIds == 0)
                {
                    logger.LogWarning(
                        "PnsrMonitoreoService: página {Page} de tipo={Tipo} repitió proyectos ya descargados; deteniendo paginación.",
                        pageNum, (int)tipo);
                    reachedEnd = true;
                    break;
                }

                allRows.AddRange(batch);
                foreach (var pid in pageIds)
                    seenProjectIds.Add(pid);

                var isLastPage = isOneToMany
                    ? (pageIds.Count > 0 ? pageIds.Count < SspInternalFetchPageSize : batch.Count < SspInternalFetchPageSize)
                    : batch.Count < SspInternalFetchPageSize;

                if (isLastPage)
                {
                    reachedEnd = true;
                    break;
                }
            }

            nextPage += batchCount;
        }

        sw.Stop();
        logger.LogInformation(
            "PnsrMonitoreoService: descarga SSP tipo={Tipo} completada en {ElapsedMs} ms ({Pages} páginas, {Rows} filas, {Projects} proyectos distintos).",
            (int)tipo, sw.ElapsedMilliseconds, pagesFetched, allRows.Count, seenProjectIds.Count);

        return allRows;
    }

    private static (byte[] GzipBytes, string HashSha256) CompressAndHashRows(IReadOnlyList<JsonObject> rows)
    {
        var rawJsonBytes = JsonSerializer.SerializeToUtf8Bytes(rows, CompactJsonOptions);
        var hash = Convert.ToHexString(SHA256.HashData(rawJsonBytes)).ToLowerInvariant();

        using var ms = new MemoryStream();
        using (var gzip = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(rawJsonBytes, 0, rawJsonBytes.Length);
        }

        return (ms.ToArray(), hash);
    }

    private static IReadOnlyList<JsonObject> DecompressRows(byte[] gzipBytes)
    {
        using var input = new MemoryStream(gzipBytes);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        var parsed = JsonSerializer.Deserialize<List<JsonObject>>(gzip, CompactJsonOptions);
        return parsed ?? [];
    }

    private string GetCurrentScopeKey() =>
        currentUser.HasGlobalScope
            ? "global"
            : currentUser.AllowedUnitIds.Count == 0
                ? "none"
                : "units:" + string.Join(",", currentUser.AllowedUnitIds.OrderBy(x => x));

    private static bool HasActiveFilters(PnsrMonitoreoFilter f) =>
        !string.IsNullOrWhiteSpace(f.Ubigeo)
        || !string.IsNullOrWhiteSpace(f.Departamento)
        || !string.IsNullOrWhiteSpace(f.Provincia)
        || !string.IsNullOrWhiteSpace(f.Distrito)
        || !string.IsNullOrWhiteSpace(f.NivelRiesgo)
        || !string.IsNullOrWhiteSpace(f.TipoCompromiso)
        || f.SoloPriorizados == true
        || f.SoloConRiesgos == true
        || f.SoloConCompromisosPendientes == true
        || f.SoloParalizadas == true;

    private static string BuildWeakETag(int tipo, string scopeKey, bool incluirDetalle, bool soloActivos, string sspHash, long localVersion, int count)
    {
        var seed = $"{tipo}|{scopeKey}|{incluirDetalle}|{soloActivos}|{sspHash}|{localVersion}|{count}";
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(seed)))[..16].ToLowerInvariant();
        return $"W/\"{digest}\"";
    }

    private static string ComputeShortETagFromBytes(byte[] bytes)
    {
        var digest = Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();
        return $"W/\"{digest}\"";
    }

    private static int AppendAndCountDistinctProjects(
        IReadOnlyList<JsonObject> batch,
        List<JsonObject> destination,
        HashSet<int> seenProjectIds)
    {
        var pageIds = new HashSet<int>();
        foreach (var row in batch)
        {
            var pid = TryReadIntNode(row, "idProyecto");
            if (pid.HasValue)
            {
                pageIds.Add(pid.Value);
                seenProjectIds.Add(pid.Value);
            }
        }

        destination.AddRange(batch);
        return pageIds.Count;
    }

    private async Task<IReadOnlyDictionary<string, ProjectEnrichmentSnapshot>> GetCachedLocalEnrichmentSnapshotAsync(
        string scopeKey,
        long localVersion,
        bool bypassCache,
        CancellationToken ct)
    {
        if (scopeKey == "none")
            return new Dictionary<string, ProjectEnrichmentSnapshot>(StringComparer.OrdinalIgnoreCase);

        var cacheKey = $"pnsr:ssp:enrichment:{scopeKey}:v={localVersion}";
        if (!bypassCache && memoryCache.TryGetValue(cacheKey, out IReadOnlyDictionary<string, ProjectEnrichmentSnapshot>? cached) && cached is not null)
            return cached;

        var gate = EnrichmentSnapshotLocks.GetOrAdd(cacheKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (!bypassCache && memoryCache.TryGetValue(cacheKey, out cached) && cached is not null)
                return cached;

            var snapshot = await BuildLocalEnrichmentSnapshotAsync(ct);
            memoryCache.Set(cacheKey, snapshot, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = L1PreSerializedTtl
            });
            return snapshot;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IReadOnlyDictionary<string, ProjectEnrichmentSnapshot>> BuildLocalEnrichmentSnapshotAsync(CancellationToken ct)
    {
        var pgQuery = db.ProyectoGestiones.AsNoTracking().Where(pg => pg.Activo);
        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return new Dictionary<string, ProjectEnrichmentSnapshot>(StringComparer.OrdinalIgnoreCase);

            pgQuery = pgQuery.Where(pg => currentUser.AllowedUnitIds.Contains(pg.UnidadOrganicaId));
        }

        var pgs = await pgQuery
            .Select(pg => new
            {
                pg.ProyectoGestionId,
                pg.Cui,
                UnidadSigla = pg.UnidadOrganica != null
                    ? (!string.IsNullOrEmpty(pg.UnidadOrganica.Sigla) ? pg.UnidadOrganica.Sigla : pg.UnidadOrganica.Codigo)
                    : null,
                UnidadNombre = pg.UnidadOrganica != null ? pg.UnidadOrganica.Nombre : null,
                Priorizacion = pg.Priorizacion != null && pg.Priorizacion.Activo && !pg.Priorizacion.Eliminado
                    ? new
                    {
                        Meta = pg.Priorizacion.MetaPriorizada != null ? pg.Priorizacion.MetaPriorizada.Descripcion : null,
                        pg.Priorizacion.FechaMeta,
                        pg.Priorizacion.Sustento,
                        pg.Priorizacion.FechaInicioVigencia,
                        UltimaFecha = pg.Priorizacion.FechaModificacion ?? pg.Priorizacion.FechaCreacion
                    }
                    : null
            })
            .ToListAsync(ct);

        if (pgs.Count == 0)
            return new Dictionary<string, ProjectEnrichmentSnapshot>(StringComparer.OrdinalIgnoreCase);

        var cacheSspRows = await db.CacheSspProyectos.AsNoTracking()
            .Select(c => new
            {
                c.Cui,
                CodigoUbigeo = c.Ubigeo != null ? c.Ubigeo.CodigoUbigeo : null,
                EstadoCodigo = c.EstadoProyecto != null ? c.EstadoProyecto.Codigo : null,
                EstadoDescripcion = c.EstadoProyecto != null ? c.EstadoProyecto.Descripcion : null,
                c.UnidadSspCodigo,
                c.Beneficiarios,
                c.AvanceFisicoReal,
                c.CostoInversion,
                c.ContratoJson
            })
            .ToListAsync(ct);

        var sspInfoByCui = cacheSspRows
            .GroupBy(x => x.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var ubigeoByCui = cacheSspRows
            .Where(x => !string.IsNullOrWhiteSpace(x.CodigoUbigeo))
            .GroupBy(x => x.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().CodigoUbigeo!, StringComparer.OrdinalIgnoreCase);

        var estadoSspByCui = cacheSspRows
            .Where(x => !string.IsNullOrWhiteSpace(x.EstadoCodigo))
            .GroupBy(x => x.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().EstadoCodigo!, StringComparer.OrdinalIgnoreCase);

        var pgIds = pgs.Select(p => p.ProyectoGestionId).ToHashSet();
        var filterByIds = pgIds.Count <= 200;
        var fechaCorte = await parameterCache.GetDateAsync("sistema.fecha_corte", DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime), ct);

        var umbral = await db.UmbralesRiesgo.AsNoTracking()
            .Where(u => u.Activo && u.FechaFinVigencia == null)
            .OrderByDescending(u => u.FechaInicioVigencia)
            .FirstOrDefaultAsync(ct)
            ?? new Domain.Entities.Cfg.UmbralRiesgo { UmbralRiesgoId = 1, CorteBajaMax = 0.050m, CorteAltaMin = 0.180m };
        var corteCrit = await parameterCache.GetDecimalAsync("riesgos.corte_critico_max_alto", Domain.Services.RiskScoringService.DefaultCorteCriticoMaxAlto, ct);

        var riesgosList = (await (filterByIds
                ? db.Riesgos.AsNoTracking().Where(r => pgIds.Contains(r.ProyectoGestionId))
                : db.Riesgos.AsNoTracking())
            .Select(r => new
            {
                r.RiesgoId,
                r.ProyectoGestionId,
                r.Codigo,
                r.Evento,
                r.Mitigable,
                r.PuntajeCalculado,
                r.FechaLimite,
                ProbVal = r.EscalaProbabilidad != null ? (decimal?)r.EscalaProbabilidad.ValorNumerico : null,
                ImpVal = r.EscalaImpacto != null ? (decimal?)r.EscalaImpacto.ValorNumerico : null,
                NivelCod = r.NivelRiesgo != null ? r.NivelRiesgo.Codigo : null,
                EstadoCod = r.EstadoRiesgo != null ? r.EstadoRiesgo.Codigo : null,
                EstadoDesc = r.EstadoRiesgo != null ? r.EstadoRiesgo.Descripcion : string.Empty,
                UltimaFecha = r.FechaModificacion ?? r.FechaCreacion
            })
            .ToListAsync(ct))
            .Where(r => pgIds.Contains(r.ProyectoGestionId) && r.EstadoCod != null && riskScoringService.IsActiveRisk(r.EstadoCod))
            .ToList();

        var riesgosByPry = riesgosList.GroupBy(r => r.ProyectoGestionId).ToDictionary(g => g.Key, g => g.ToList());

        var alertasCriticasByPry = (await (filterByIds
                ? db.Alertas.AsNoTracking().Where(a => a.Vigente && a.Severidad == "Crítica" && pgIds.Contains(a.ProyectoGestionId))
                : db.Alertas.AsNoTracking().Where(a => a.Vigente && a.Severidad == "Crítica"))
            .GroupBy(a => a.ProyectoGestionId)
            .Select(g => new { ProyectoGestionId = g.Key, Count = g.Count() })
            .ToListAsync(ct))
            .Where(x => pgIds.Contains(x.ProyectoGestionId))
            .ToDictionary(x => x.ProyectoGestionId, x => x.Count);

        var compromisosList = (await (filterByIds
                ? db.Compromisos.AsNoTracking().Where(c => pgIds.Contains(c.ProyectoGestionId))
                : db.Compromisos.AsNoTracking())
            .Select(c => new
            {
                c.CompromisoId,
                c.ProyectoGestionId,
                c.Codigo,
                c.TipoCompromiso,
                c.Problema,
                c.Decision,
                c.ResponsableTexto,
                c.FechaCompromiso,
                c.EstadoCompromiso,
                UltimaFecha = c.FechaModificacion ?? c.FechaCreacion
            })
            .ToListAsync(ct))
            .Where(c => pgIds.Contains(c.ProyectoGestionId))
            .ToList();

        var compromisosByPry = compromisosList.GroupBy(c => c.ProyectoGestionId).ToDictionary(g => g.Key, g => g.ToList());

        var destrabeByPry = (await (filterByIds
                ? db.DestrabeFichas.AsNoTracking().Where(d => d.Activo && pgIds.Contains(d.ProyectoGestionId))
                : db.DestrabeFichas.AsNoTracking().Where(d => d.Activo))
            .Select(d => new DestrabeSnapshot(
                d.ProyectoGestionId,
                d.EstadoObra,
                d.SubEstado,
                d.Motivo,
                d.HitoActual,
                d.FechaParalizacion,
                d.FechaEstimadaDestrabe,
                d.EstadoSituacional,
                d.AccionesDestrabe,
                d.AccionesReactivacion,
                d.Responsable,
                d.PresupuestoNecesario2027,
                d.Apm2027,
                d.ProcesoSeleccionJson,
                d.MotivoInclusionRetiro,
                d.FechaActualizacion,
                d.FechaModificacion ?? d.FechaCreacion))
            .ToListAsync(ct))
            .Where(d => pgIds.Contains(d.ProyectoGestionId))
            .GroupBy(d => d.ProyectoGestionId)
            .ToDictionary(g => g.Key, g => g.First());

        var ultimoSeguimientoByPry = (await (filterByIds
                ? db.SeguimientosSemanales.AsNoTracking().Where(s => pgIds.Contains(s.ProyectoGestionId))
                : db.SeguimientosSemanales.AsNoTracking())
            .GroupBy(s => s.ProyectoGestionId)
            .Select(g => new
            {
                ProyectoGestionId = g.Key,
                UltimaFecha = g.Max(x => x.FechaModificacion ?? x.FechaCreacion)
            })
            .ToListAsync(ct))
            .Where(x => pgIds.Contains(x.ProyectoGestionId))
            .ToDictionary(x => x.ProyectoGestionId, x => x.UltimaFecha);

        var result = new Dictionary<string, ProjectEnrichmentSnapshot>(pgs.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pg in pgs)
        {
            if (result.ContainsKey(pg.Cui)) continue;

            var pRisks = riesgosByPry.TryGetValue(pg.ProyectoGestionId, out var rList) ? rList : [];
            var tuples = pRisks
                .Where(r => r.ProbVal.HasValue && r.ImpVal.HasValue && r.EstadoCod is not null)
                .Select(r => (r.ProbVal!.Value, r.ImpVal!.Value, r.Mitigable, r.EstadoCod!));
            var nivelRaw = riskScoringService.EvaluateProjectRiskLevel(tuples, umbral, corteCrit);
            var nivel = FormatRiskLevelDisplay(nivelRaw);
            var (semaforo, colorHex) = MapRiskSemaforoAndColor(nivelRaw);
            var maxScore = pRisks.Count > 0 ? pRisks.Max(r => r.PuntajeCalculado) : 0m;
            var critCount = pRisks.Count(r => r.NivelCod == "CRITICO" || (!r.Mitigable && r.PuntajeCalculado >= umbral.CorteAltaMin));
            var highCount = pRisks.Count(r => r.NivelCod == "ALTA" || (r.Mitigable && r.PuntajeCalculado >= umbral.CorteAltaMin));
            var modCount = pRisks.Count(r => r.NivelCod == "MODERADA");
            var lowCount = pRisks.Count(r => r.NivelCod == "BAJA");
            var alertasCrit = alertasCriticasByPry.GetValueOrDefault(pg.ProyectoGestionId, 0);

            var riskItems = pRisks.Select(r => new RiskItemSnapshot(
                r.RiesgoId,
                r.Codigo,
                FormatRiskLevelDisplay(r.NivelCod),
                r.EstadoDesc,
                r.Evento,
                r.Mitigable,
                r.FechaLimite,
                r.PuntajeCalculado)).ToList();

            var pComps = compromisosByPry.TryGetValue(pg.ProyectoGestionId, out var cList) ? cList : [];
            var compTipoCompromiso = pComps.Count(c => string.Equals(c.TipoCompromiso, "Compromiso", StringComparison.OrdinalIgnoreCase));
            var compTipoContingencia = pComps.Count(c => string.Equals(c.TipoCompromiso, "Contingencia", StringComparison.OrdinalIgnoreCase));
            var compPend = pComps.Count(c => string.Equals(c.EstadoCompromiso, "Pendiente", StringComparison.OrdinalIgnoreCase));
            var compCurso = pComps.Count(c => string.Equals(c.EstadoCompromiso, "En curso", StringComparison.OrdinalIgnoreCase));
            var compCump = pComps.Count(c => string.Equals(c.EstadoCompromiso, "Cumplido", StringComparison.OrdinalIgnoreCase));
            var compVenc = pComps.Count(c => !string.Equals(c.EstadoCompromiso, "Cumplido", StringComparison.OrdinalIgnoreCase) && c.FechaCompromiso < fechaCorte);

            var compItems = pComps.Select(c => new CompromisoItemSnapshot(
                c.CompromisoId,
                c.Codigo,
                c.TipoCompromiso,
                c.Problema,
                c.Decision,
                c.ResponsableTexto,
                c.FechaCompromiso,
                c.EstadoCompromiso)).ToList();

            destrabeByPry.TryGetValue(pg.ProyectoGestionId, out var destrabe);
            var estadoSsp = estadoSspByCui.GetValueOrDefault(pg.Cui);
            var esParalizadaSsp = !string.IsNullOrWhiteSpace(estadoSsp)
                && (estadoSsp.Contains("PARALIZ", StringComparison.OrdinalIgnoreCase)
                    || estadoSsp.Contains("SUSPEND", StringComparison.OrdinalIgnoreCase));
            var esParalizadaFicha = destrabe is not null
                && !string.Equals(destrabe.EstadoObra, "Reactivada", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(destrabe.EstadoObra, "Culminada", StringComparison.OrdinalIgnoreCase);
            var esParalizada = esParalizadaFicha || (destrabe is null && esParalizadaSsp);

            sspInfoByCui.TryGetValue(pg.Cui, out var sspInfo);
            var estadoProyecto = !string.IsNullOrWhiteSpace(sspInfo?.EstadoDescripcion)
                ? sspInfo.EstadoDescripcion
                : (!string.IsNullOrWhiteSpace(sspInfo?.EstadoCodigo) ? sspInfo.EstadoCodigo : null);
            var unidadPnsr = !string.IsNullOrWhiteSpace(pg.UnidadSigla)
                ? pg.UnidadSigla
                : (!string.IsNullOrWhiteSpace(sspInfo?.UnidadSspCodigo) ? sspInfo.UnidadSspCodigo : null);
            decimal? montoInversion = sspInfo is not null ? sspInfo.CostoInversion : null;
            int? beneficiarios = sspInfo?.Beneficiarios;
            decimal? avanceFisico = sspInfo?.AvanceFisicoReal;
            decimal? montoEjecutado = ExtractDevengadoAcumulado(sspInfo?.ContratoJson);

            DateTimeOffset? destrabeUpdateUtc = destrabe?.UltimaFechaUtc;
            DateTimeOffset? sigepirUpdateUtc = null;
            string? sigepirUpdateModulo = null;

            void ConsiderSigepirUpdate(DateTimeOffset? candidateUtc, string modulo)
            {
                if (!candidateUtc.HasValue) return;
                if (!sigepirUpdateUtc.HasValue || candidateUtc.Value > sigepirUpdateUtc.Value)
                {
                    sigepirUpdateUtc = candidateUtc.Value;
                    sigepirUpdateModulo = modulo;
                }
            }

            if (pRisks.Count > 0)
                ConsiderSigepirUpdate(pRisks.Max(r => r.UltimaFecha), "Riesgos");
            if (pComps.Count > 0)
                ConsiderSigepirUpdate(pComps.Max(c => c.UltimaFecha), "Compromisos");
            if (pg.Priorizacion is not null)
                ConsiderSigepirUpdate(pg.Priorizacion.UltimaFecha, "Priorización");
            if (ultimoSeguimientoByPry.TryGetValue(pg.ProyectoGestionId, out var ultSegUtc))
                ConsiderSigepirUpdate(ultSegUtc, "Seguimiento");

            result[pg.Cui] = new ProjectEnrichmentSnapshot(
                FallbackUbigeo6: ubigeoByCui.GetValueOrDefault(pg.Cui),
                EstadoProyecto: estadoProyecto,
                UnidadPnsr: unidadPnsr,
                UnidadPnsrNombre: pg.UnidadNombre,
                Beneficiarios: beneficiarios,
                AvanceFisico: avanceFisico,
                MontoInversion: montoInversion,
                MontoEjecutado: montoEjecutado,
                NivelRiesgo: nivel,
                SeveridadSemaforo: semaforo,
                ColorHex: colorHex,
                PuntajeMaximo: maxScore,
                RiesgosTotalActivos: pRisks.Count,
                RiesgosCriticos: critCount,
                RiesgosAltos: highCount,
                RiesgosModerados: modCount,
                RiesgosBajos: lowCount,
                AlertasCriticas: alertasCrit,
                RiesgoItems: riskItems,
                EsPriorizado: pg.Priorizacion is not null,
                PriorizacionMeta: pg.Priorizacion?.Meta,
                PriorizacionFechaMeta: pg.Priorizacion?.FechaMeta,
                PriorizacionSustento: pg.Priorizacion?.Sustento,
                PriorizacionFechaDesde: pg.Priorizacion?.FechaInicioVigencia,
                CompromisosTotal: pComps.Count,
                CompromisosTipoCompromiso: compTipoCompromiso,
                CompromisosTipoContingencia: compTipoContingencia,
                CompromisosPendientes: compPend,
                CompromisosEnCurso: compCurso,
                CompromisosCumplidos: compCump,
                CompromisosVencidos: compVenc,
                CompromisoItems: compItems,
                EsParalizada: esParalizada,
                EstadoSspParalizacion: esParalizadaSsp ? estadoSsp : null,
                Destrabe: destrabe,
                UltimaActualizacionDestrabeUtc: destrabeUpdateUtc,
                UltimaActualizacionSigepirUtc: sigepirUpdateUtc,
                UltimaActualizacionSigepirModulo: sigepirUpdateModulo);
        }

        return result;
    }

    private static JsonObject BuildRiesgoNode(ProjectEnrichmentSnapshot? info, bool incluirDetalle)
    {
        var itemsArray = new JsonArray();
        if (incluirDetalle && info is not null && info.RiesgoItems.Count > 0)
        {
            foreach (var r in info.RiesgoItems)
            {
                itemsArray.Add(new JsonObject
                {
                    ["id"] = r.Id,
                    ["codigo"] = r.Codigo,
                    ["nivel"] = r.Nivel,
                    ["estado"] = r.Estado,
                    ["evento"] = r.Evento,
                    ["mitigable"] = r.Mitigable,
                    ["fechaLimite"] = r.FechaLimite?.ToString("yyyy-MM-dd"),
                    ["puntaje"] = r.Puntaje
                });
            }
        }

        return new JsonObject
        {
            ["nivelRiesgo"] = info?.NivelRiesgo ?? "Sin riesgos registrados",
            ["severidadSemaforo"] = info?.SeveridadSemaforo ?? "Sin riesgos registrados",
            ["colorHex"] = info?.ColorHex ?? "#7F8FA6",
            ["puntajeMaximo"] = info?.PuntajeMaximo ?? 0m,
            ["totalActivos"] = info?.RiesgosTotalActivos ?? 0,
            ["totalCriticos"] = info?.RiesgosCriticos ?? 0,
            ["totalAltos"] = info?.RiesgosAltos ?? 0,
            ["totalModerados"] = info?.RiesgosModerados ?? 0,
            ["totalBajos"] = info?.RiesgosBajos ?? 0,
            ["alertasCriticas"] = info?.AlertasCriticas ?? 0,
            ["items"] = itemsArray
        };
    }

    private static JsonObject BuildPriorizadoNode(ProjectEnrichmentSnapshot? info) =>
        new()
        {
            ["esPriorizado"] = info?.EsPriorizado ?? false,
            ["meta"] = info?.PriorizacionMeta,
            ["fechaMeta"] = info?.PriorizacionFechaMeta?.ToString("yyyy-MM-dd"),
            ["sustento"] = info?.PriorizacionSustento,
            ["fechaDesde"] = info?.PriorizacionFechaDesde?.ToString("yyyy-MM-dd")
        };

    private static JsonObject BuildCompromisosNode(ProjectEnrichmentSnapshot? info, bool incluirDetalle)
    {
        var itemsArray = new JsonArray();
        if (incluirDetalle && info is not null && info.CompromisoItems.Count > 0)
        {
            foreach (var c in info.CompromisoItems)
            {
                itemsArray.Add(new JsonObject
                {
                    ["id"] = c.Id,
                    ["codigo"] = c.Codigo,
                    ["tipo"] = c.Tipo,
                    ["problema"] = c.Problema,
                    ["decision"] = c.Decision,
                    ["responsable"] = c.Responsable,
                    ["fechaCompromiso"] = c.FechaCompromiso.ToString("yyyy-MM-dd"),
                    ["estado"] = c.Estado
                });
            }
        }

        var esCompromiso = (info?.CompromisosTipoCompromiso ?? 0) > 0;
        var esContingencia = (info?.CompromisosTipoContingencia ?? 0) > 0;
        string? tipoDominante = esCompromiso && esContingencia
            ? "Compromiso y Contingencia"
            : esCompromiso
                ? "Compromiso"
                : esContingencia
                    ? "Contingencia"
                    : null;

        return new JsonObject
        {
            ["esCompromiso"] = esCompromiso,
            ["esContingencia"] = esContingencia,
            ["tipo"] = tipoDominante,
            ["total"] = info?.CompromisosTotal ?? 0,
            ["totalCompromiso"] = info?.CompromisosTipoCompromiso ?? 0,
            ["totalContingencia"] = info?.CompromisosTipoContingencia ?? 0,
            ["pendientes"] = info?.CompromisosPendientes ?? 0,
            ["enCurso"] = info?.CompromisosEnCurso ?? 0,
            ["cumplidos"] = info?.CompromisosCumplidos ?? 0,
            ["vencidos"] = info?.CompromisosVencidos ?? 0,
            ["items"] = itemsArray
        };
    }

    private static JsonObject BuildObrasParalizadasNode(ProjectEnrichmentSnapshot? info, bool incluirDetalle)
    {
        var d = info?.Destrabe;
        var esParalizada = info?.EsParalizada ?? false;
        var estadoObra = d?.EstadoObra ?? (info?.EstadoSspParalizacion is not null ? "Paralizada" : null);

        JsonObject? detalleNode = null;
        if (incluirDetalle && d is not null)
        {
            detalleNode = new JsonObject
            {
                ["estadoSituacional"] = d.EstadoSituacional,
                ["accionesDestrabe"] = d.AccionesDestrabe,
                ["accionesReactivacion"] = d.AccionesReactivacion,
                ["procesoSeleccionJson"] = d.ProcesoSeleccionJson,
                ["motivoInclusionRetiro"] = d.MotivoInclusionRetiro
            };
        }

        return new JsonObject
        {
            ["enDesarrollo"] = false,
            ["estadoModulo"] = "ACTIVO",
            ["esParalizada"] = esParalizada,
            ["tieneFichaDestrabe"] = d is not null,
            ["estadoObra"] = estadoObra,
            ["subEstado"] = d?.SubEstado,
            ["motivo"] = d?.Motivo,
            ["hitoActual"] = d?.HitoActual,
            ["fechaParalizacion"] = d?.FechaParalizacion,
            ["fechaEstimadaDestrabe"] = d?.FechaEstimadaDestrabe,
            ["responsable"] = d?.Responsable,
            ["presupuestoNecesario2027"] = d?.PresupuestoNecesario2027,
            ["apm2027"] = d?.Apm2027,
            ["fechaActualizacion"] = d?.FechaActualizacion.ToString("yyyy-MM-dd"),
            ["detalle"] = detalleNode
        };
    }

    private static void PopulateIdMetaMap(IReadOnlyList<JsonObject> rows, ConcurrentDictionary<int, SspIdMeta> map)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            var obj = rows[i];
            var cui = TryReadStringNode(obj, "codigoUnificado");
            var idPry = TryReadIntNode(obj, "idProyecto");
            if (idPry.HasValue && !string.IsNullOrWhiteSpace(cui))
            {
                map[idPry.Value] = new SspIdMeta(
                    cui.Trim(),
                    TryReadStringNode(obj, "depa") ?? TryReadStringNode(obj, "departamento"),
                    TryReadStringNode(obj, "prov") ?? TryReadStringNode(obj, "provincia"),
                    TryReadStringNode(obj, "dist") ?? TryReadStringNode(obj, "distrito"),
                    TryReadStringNode(obj, "ubigeo"));
            }
        }
    }

    private static string ExtractDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsAsciiDigit(ch))
                sb.Append(ch);
        }

        return sb.ToString();
    }

    private static ParsedUbigeoInfo ParseUbigeo(string? rawSspUbigeo, string? fallbackUbigeo6)
    {
        var ccppLista = new List<string>();
        string? dist6 = null;
        string? fuente = null;

        if (!string.IsNullOrWhiteSpace(rawSspUbigeo))
        {
            var parts = rawSspUbigeo.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                var digits = ExtractDigits(part);
                if (digits.Length < 6) continue;

                dist6 ??= digits[..6];
                if (digits.Length >= 10)
                {
                    var ccpp10 = digits[..10];
                    if (!ccppLista.Contains(ccpp10))
                        ccppLista.Add(ccpp10);
                }
            }

            if (dist6 is not null && dist6 != "000000")
                fuente = "SSP";
            else
                dist6 = null;
        }

        if (dist6 is null && !string.IsNullOrWhiteSpace(fallbackUbigeo6))
        {
            var fbDigits = ExtractDigits(fallbackUbigeo6);
            if (fbDigits.Length >= 6 && fbDigits[..6] != "000000")
            {
                dist6 = fbDigits[..6];
                fuente = "BD_LOCAL";
            }
        }

        return new ParsedUbigeoInfo(
            Departamento: dist6 is not null ? dist6[..2] : null,
            Provincia: dist6 is not null ? dist6[..4] : null,
            Distrito: dist6,
            Ccpp: ccppLista.Count > 0 ? ccppLista[0] : null,
            CcppLista: ccppLista,
            Fuente: fuente);
    }

    private static JsonObject BuildUbigeoNode(ParsedUbigeoInfo ub)
    {
        var ccppArr = new JsonArray();
        foreach (var code in ub.CcppLista)
            ccppArr.Add(code);

        return new JsonObject
        {
            ["departamento"] = ub.Departamento,
            ["provincia"] = ub.Provincia,
            ["distrito"] = ub.Distrito,
            ["ccpp"] = ub.Ccpp,
            ["ccppLista"] = ccppArr,
            ["fuente"] = ub.Fuente
        };
    }

    private static bool MatchesUbigeo(ParsedUbigeoInfo ub, string digitsFilter)
    {
        if (digitsFilter.Length > 6)
            return ub.CcppLista.Any(c => c.StartsWith(digitsFilter, StringComparison.Ordinal));

        return ub.Distrito is not null && ub.Distrito.StartsWith(digitsFilter, StringComparison.Ordinal);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var formD = value.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToUpperInvariant(ch));
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool MatchesTipoCompromiso(ProjectEnrichmentSnapshot info, string expectedNormalized) =>
        expectedNormalized switch
        {
            "COMPROMISO" => info.CompromisosTipoCompromiso > 0,
            "CONTINGENCIA" => info.CompromisosTipoContingencia > 0,
            "AMBOS" => info.CompromisosTipoCompromiso > 0 && info.CompromisosTipoContingencia > 0,
            _ => false
        };

    private static bool MatchesLocation(JsonObject row, string? cachedMetaValue, string primaryProp, string fallbackProp, string expectedNormalized)
    {
        var val = TryReadStringNode(row, primaryProp) ?? TryReadStringNode(row, fallbackProp) ?? cachedMetaValue;
        return !string.IsNullOrWhiteSpace(val) && NormalizeText(val) == expectedNormalized;
    }

    internal static string FormatRiskLevelDisplay(string? riskLevel) =>
        NormalizeText(riskLevel) switch
        {
            "CRITICO" => "Crítico",
            "ALTO" or "ALTA" => "Alto",
            "MODERADO" or "MODERADA" or "MEDIO" or "MEDIA" => "Moderado",
            "BAJO" or "BAJA" => "Bajo",
            _ => "Sin riesgos registrados"
        };

    internal static bool MatchesRiskLevel(string actualNivel, string expectedNormalized)
    {
        var actualNorm = NormalizeText(actualNivel);
        return expectedNormalized switch
        {
            "ALTOS" => actualNorm is "CRITICO" or "ALTO" or "ALTA",
            "CRIT" or "CRITICO" => actualNorm == "CRITICO",
            "ALTO" or "ALTA" => actualNorm is "ALTO" or "ALTA",
            "MEDIO" or "MEDIA" or "MODERADO" or "MODERADA" => actualNorm is "MODERADO" or "MODERADA",
            "BAJO" or "BAJA" => actualNorm is "BAJO" or "BAJA",
            "SIN_RIESGO" or "SIN RIESGO" or "SIN RIESGO REGISTRADO" or "SIN_RIESGO_REGISTRADO" or "SIN RIESGOS REGISTRADOS" or "SIN_RIESGOS_REGISTRADOS" or "NINGUNO" => actualNorm == "SIN RIESGOS REGISTRADOS",
            _ => actualNorm == expectedNormalized
        };
    }

    internal static (string Semaforo, string ColorHex) MapRiskSemaforoAndColor(string? riskLevel) =>
        NormalizeText(riskLevel) switch
        {
            "CRITICO" => ("CRITICO_ROJO", "#DF1021"),
            "ALTO" or "ALTA" => ("ALTO_NARANJA", "#F28C28"),
            "MODERADO" or "MODERADA" or "MEDIO" or "MEDIA" => ("MODERADO_AMARILLO", "#FCBA40"),
            "BAJO" or "BAJA" => ("BAJO_VERDE", "#1E8E3E"),
            _ => ("Sin riesgos registrados", "#7F8FA6")
        };

    internal static decimal? ExtractDevengadoAcumulado(string? contratoJson)
    {
        if (string.IsNullOrWhiteSpace(contratoJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(contratoJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            if (TryReadNestedDecimal(root, "ssiMef", "devengadoAcumulado", out var ssiDev))
                return ssiDev;
            if (TryReadNestedDecimal(root, "ssp", "devengadoAcumulado", out var sspDev))
                return sspDev;
            if (TryReadDecimalProperty(root, "devengadoAcumulado", out var rootDev))
                return rootDev;
        }
        catch (JsonException)
        {
        }
        return null;
    }

    private static bool TryReadNestedDecimal(JsonElement root, string sectionName, string propName, out decimal value)
    {
        value = 0m;
        foreach (var prop in root.EnumerateObject())
        {
            if (string.Equals(prop.Name, sectionName, StringComparison.OrdinalIgnoreCase)
                && prop.Value.ValueKind == JsonValueKind.Object)
            {
                return TryReadDecimalProperty(prop.Value, propName, out value);
            }
        }
        return false;
    }

    private static bool TryReadDecimalProperty(JsonElement obj, string propName, out decimal value)
    {
        value = 0m;
        foreach (var prop in obj.EnumerateObject())
        {
            if (!string.Equals(prop.Name, propName, StringComparison.OrdinalIgnoreCase)) continue;
            if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDecimal(out value))
                return true;
            if (prop.Value.ValueKind == JsonValueKind.String
                && decimal.TryParse(prop.Value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value))
                return true;
        }
        return false;
    }

    private static string? TryReadStringNode(JsonObject obj, string prop)
    {
        if (obj.TryGetPropertyValue(prop, out var node))
            return node is JsonValue jv ? jv.ToString() : null;

        foreach (var kv in obj)
        {
            if (string.Equals(kv.Key, prop, StringComparison.OrdinalIgnoreCase))
                return kv.Value is JsonValue jv ? jv.ToString() : null;
        }

        return null;
    }

    private static int? TryReadIntNode(JsonObject obj, string prop)
    {
        var raw = TryReadStringNode(obj, prop);
        return int.TryParse(raw, out var val) ? val : null;
    }

    private sealed record RiskItemSnapshot(
        long Id,
        string Codigo,
        string? Nivel,
        string Estado,
        string Evento,
        bool Mitigable,
        DateOnly? FechaLimite,
        decimal Puntaje);

    private sealed record CompromisoItemSnapshot(
        long Id,
        string Codigo,
        string Tipo,
        string Problema,
        string? Decision,
        string Responsable,
        DateOnly FechaCompromiso,
        string Estado);

    private sealed record DestrabeSnapshot(
        long ProyectoGestionId,
        string EstadoObra,
        string? SubEstado,
        string? Motivo,
        string? HitoActual,
        string? FechaParalizacion,
        string? FechaEstimadaDestrabe,
        string? EstadoSituacional,
        string? AccionesDestrabe,
        string? AccionesReactivacion,
        string? Responsable,
        decimal? PresupuestoNecesario2027,
        decimal? Apm2027,
        string? ProcesoSeleccionJson,
        string? MotivoInclusionRetiro,
        DateOnly FechaActualizacion,
        DateTimeOffset UltimaFechaUtc);

    internal sealed record SourceTimestampInfo(
        string FechaHora,
        string FechaFormateada,
        string? Modulo = null);

    internal sealed record ProjectUpdateBySource(
        SourceTimestampInfo Ssp,
        SourceTimestampInfo? ObrasParalizadas,
        SourceTimestampInfo? Sigepir);

    internal sealed record ProjectUpdateInfo(
        string FechaHora,
        string FechaHoraUtc,
        string FechaFormateada,
        string Fuente,
        string FuenteCodigo,
        string? Modulo,
        string Texto,
        ProjectUpdateBySource PorFuente);

    internal static TimeZoneInfo ResolvePeruTimeZone(string? configuredTimeZoneId)
    {
        foreach (var id in new[] { configuredTimeZoneId, "America/Lima", "SA Pacific Standard Time" })
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("PET", TimeSpan.FromHours(-5), "Peru Time", "Peru Standard Time");
    }

    internal static SourceTimestampInfo FormatSourceTimestamp(DateTimeOffset utcTimestamp, TimeZoneInfo peruTimeZone, string? modulo = null)
    {
        var localPeru = TimeZoneInfo.ConvertTime(utcTimestamp.ToUniversalTime(), peruTimeZone);
        return new SourceTimestampInfo(
            FechaHora: localPeru.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            FechaFormateada: localPeru.ToString("dd/MM/yyyy, HH:mm", CultureInfo.InvariantCulture),
            Modulo: modulo);
    }

    internal static ProjectUpdateInfo ResolveProjectUpdateInfo(
        DateTimeOffset sspUpdatedAtUtc,
        DateTimeOffset? destrabeUpdatedAtUtc,
        DateTimeOffset? sigepirUpdatedAtUtc,
        string? sigepirModulo,
        TimeZoneInfo peruTimeZone,
        SourceTimestampInfo? precomputedSspStamp = null)
    {
        var sspStamp = precomputedSspStamp ?? FormatSourceTimestamp(sspUpdatedAtUtc, peruTimeZone);
        var destrabeStamp = destrabeUpdatedAtUtc.HasValue
            ? FormatSourceTimestamp(destrabeUpdatedAtUtc.Value, peruTimeZone, "Destrabe")
            : null;
        var sigepirStamp = sigepirUpdatedAtUtc.HasValue
            ? FormatSourceTimestamp(sigepirUpdatedAtUtc.Value, peruTimeZone, sigepirModulo)
            : null;

        var effectiveUtc = sspUpdatedAtUtc.ToUniversalTime();
        var winningStamp = sspStamp;
        var fuente = "SSP";
        var fuenteCodigo = "SSP";
        string? modulo = null;

        if (destrabeUpdatedAtUtc.HasValue && destrabeUpdatedAtUtc.Value.ToUniversalTime() > effectiveUtc)
        {
            effectiveUtc = destrabeUpdatedAtUtc.Value.ToUniversalTime();
            winningStamp = destrabeStamp!;
            fuente = "Obras paralizadas";
            fuenteCodigo = "OBRAS_PARALIZADAS";
            modulo = "Destrabe";
        }

        if (sigepirUpdatedAtUtc.HasValue && sigepirUpdatedAtUtc.Value.ToUniversalTime() > effectiveUtc)
        {
            effectiveUtc = sigepirUpdatedAtUtc.Value.ToUniversalTime();
            winningStamp = sigepirStamp!;
            fuente = "SIGEPIR";
            fuenteCodigo = "SIGEPIR";
            modulo = sigepirModulo;
        }

        var texto = $"Actualizado al {winningStamp.FechaFormateada} – Fuente: {fuente}";

        return new ProjectUpdateInfo(
            FechaHora: winningStamp.FechaHora,
            FechaHoraUtc: effectiveUtc.ToString("O", CultureInfo.InvariantCulture),
            FechaFormateada: winningStamp.FechaFormateada,
            Fuente: fuente,
            FuenteCodigo: fuenteCodigo,
            Modulo: modulo,
            Texto: texto,
            PorFuente: new ProjectUpdateBySource(sspStamp, destrabeStamp, sigepirStamp));
    }

    private static JsonObject? BuildSourceTimestampNode(SourceTimestampInfo? stamp, bool includeModulo) =>
        stamp is null
            ? null
            : includeModulo
                ? new JsonObject
                {
                    ["fechaHora"] = stamp.FechaHora,
                    ["fechaFormateada"] = stamp.FechaFormateada,
                    ["modulo"] = stamp.Modulo
                }
                : new JsonObject
                {
                    ["fechaHora"] = stamp.FechaHora,
                    ["fechaFormateada"] = stamp.FechaFormateada
                };

    private static JsonObject BuildActualizacionNode(
        DateTimeOffset sspUpdatedAtUtc,
        SourceTimestampInfo sspSourceStamp,
        ProjectEnrichmentSnapshot? info,
        TimeZoneInfo peruTimeZone)
    {
        var resolved = ResolveProjectUpdateInfo(
            sspUpdatedAtUtc,
            info?.UltimaActualizacionDestrabeUtc,
            info?.UltimaActualizacionSigepirUtc,
            info?.UltimaActualizacionSigepirModulo,
            peruTimeZone,
            sspSourceStamp);

        return new JsonObject
        {
            ["fechaHora"] = resolved.FechaHora,
            ["fechaHoraUtc"] = resolved.FechaHoraUtc,
            ["fechaFormateada"] = resolved.FechaFormateada,
            ["fuente"] = resolved.Fuente,
            ["fuenteCodigo"] = resolved.FuenteCodigo,
            ["modulo"] = resolved.Modulo,
            ["texto"] = resolved.Texto,
            ["porFuente"] = new JsonObject
            {
                ["ssp"] = BuildSourceTimestampNode(resolved.PorFuente.Ssp, includeModulo: false),
                ["obrasParalizadas"] = BuildSourceTimestampNode(resolved.PorFuente.ObrasParalizadas, includeModulo: false),
                ["sigepir"] = BuildSourceTimestampNode(resolved.PorFuente.Sigepir, includeModulo: true)
            }
        };
    }

    private sealed record ProjectEnrichmentSnapshot(
        string? FallbackUbigeo6,
        string? EstadoProyecto,
        string? UnidadPnsr,
        string? UnidadPnsrNombre,
        int? Beneficiarios,
        decimal? AvanceFisico,
        decimal? MontoInversion,
        decimal? MontoEjecutado,
        string NivelRiesgo,
        string SeveridadSemaforo,
        string ColorHex,
        decimal PuntajeMaximo,
        int RiesgosTotalActivos,
        int RiesgosCriticos,
        int RiesgosAltos,
        int RiesgosModerados,
        int RiesgosBajos,
        int AlertasCriticas,
        IReadOnlyList<RiskItemSnapshot> RiesgoItems,
        bool EsPriorizado,
        string? PriorizacionMeta,
        DateOnly? PriorizacionFechaMeta,
        string? PriorizacionSustento,
        DateOnly? PriorizacionFechaDesde,
        int CompromisosTotal,
        int CompromisosTipoCompromiso,
        int CompromisosTipoContingencia,
        int CompromisosPendientes,
        int CompromisosEnCurso,
        int CompromisosCumplidos,
        int CompromisosVencidos,
        IReadOnlyList<CompromisoItemSnapshot> CompromisoItems,
        bool EsParalizada,
        string? EstadoSspParalizacion,
        DestrabeSnapshot? Destrabe,
        DateTimeOffset? UltimaActualizacionDestrabeUtc,
        DateTimeOffset? UltimaActualizacionSigepirUtc,
        string? UltimaActualizacionSigepirModulo);
}

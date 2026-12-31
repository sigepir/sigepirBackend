using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.ValueObjects;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Services;

namespace PNSR.SGPI.Infrastructure.ExternalServices.Ssp;

/// <summary>
/// Adaptador principal de <see cref="ISspClient"/> conectado a la API oficial del SSP-MVCS (secciones 1..10).
/// </summary>
public sealed partial class SspMonitoreoSspClient(
    ISspSincronizacionService sspSyncService,
    IOptions<SspOptions> optionsAccessor,
    IParameterCache parameterCache,
    IMemoryCache memoryCache,
    TimeProvider timeProvider,
    ILogger<SspMonitoreoSspClient> logger) : ISspClient
{
    private static readonly JsonSerializerOptions JsonOutOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex HtmlBreakRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    private async Task<IReadOnlyList<T>> SafeDescargarSeccionAsync<T>(
        SspSeccionTipo tipo,
        Func<T, int?> projectIdSelector,
        CancellationToken ct)
    {
        try
        {
            return await sspSyncService.DescargarSeccionCompletaAsync(tipo, projectIdSelector, ct: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(
                ex,
                "SspMonitoreoSspClient: sección secundaria tipo={Tipo} falló; se continúa con las demás secciones.",
                (int)tipo);
            return [];
        }
    }

    public const string CacheKey = "ssp:monitoreo:projects";
    private static readonly SemaphoreSlim CacheLock = new(1, 1);
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(3);

    public async Task<IReadOnlyList<SspProjectPayload>> FetchProjectsAsync(
        DateOnly? updatedSince = null,
        CancellationToken ct = default)
    {
        if (!HasConfiguredCredentials())
        {
            logger.LogWarning(
                "SspMonitoreoSspClient: credenciales 'SspApi:Usuario/Clave' no configuradas; sincronización SSP omitida.");
            return [];
        }

        if (updatedSince is null && memoryCache.TryGetValue(CacheKey, out IReadOnlyList<SspProjectPayload>? cached) && cached is { Count: > 0 })
        {
            return cached;
        }

        await CacheLock.WaitAsync(ct);
        try
        {
            if (updatedSince is null && memoryCache.TryGetValue(CacheKey, out IReadOnlyList<SspProjectPayload>? cachedAfterLock) && cachedAfterLock is { Count: > 0 })
            {
                return cachedAfterLock;
            }

            var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

            // Descarga paginada por proyectos de todas las secciones activas del SSP (omitiendo lógica de paralizados)
            var t1Task = sspSyncService.DescargarSeccionCompletaAsync<SspProyectoDatosGeneralesDto>(
                SspSeccionTipo.DatosGeneralesUbicacion, x => x.IdProyecto, ct: ct);
            var t2Task = SafeDescargarSeccionAsync<SspProyectoFinanciamientoDto>(
                SspSeccionTipo.FinanciamientoMefPia, x => x.IdProyecto, ct);
            var t3Task = SafeDescargarSeccionAsync<SspProyectoContratoDto>(
                SspSeccionTipo.ContratosObraSupervision, x => x.IdProyecto, ct);
            var t4Task = SafeDescargarSeccionAsync<SspProyectoAvanceSeguimientoDto>(
                SspSeccionTipo.AvancesPlazosSeguimiento, x => x.IdProyecto, ct);
            var t5Task = SafeDescargarSeccionAsync<SspProyectoLiquidacionDto>(
                SspSeccionTipo.LiquidacionRecepcion, x => x.IdProyecto, ct);
            var t6Task = SafeDescargarSeccionAsync<SspProyectoAdelantoDto>(
                SspSeccionTipo.Adelantos, x => x.IdProyecto, ct);
            var t7Task = SafeDescargarSeccionAsync<SspProyectoCartaFianzaDto>(
                SspSeccionTipo.CartasFianza, x => x.IdProyecto, ct);
            var t9Task = SafeDescargarSeccionAsync<SspProyectoAmpliacionPresupuestoDto>(
                SspSeccionTipo.AmpliacionesPresupuestos, x => x.IdProyecto, ct);
            var t10Task = SafeDescargarSeccionAsync<SspProyectoMetaSaneamientoDto>(
                SspSeccionTipo.MetasSaneamiento, x => x.IdProyecto, ct);

            await Task.WhenAll(t1Task, t2Task, t3Task, t4Task, t5Task, t6Task, t7Task, t9Task, t10Task);

            var generales = await t1Task;
            if (generales.Count == 0)
            {
                logger.LogWarning("SspMonitoreoSspClient: tipo=1 devolvió 0 proyectos desde la API SSP-MVCS.");
                return [];
            }

            var finById = (await t2Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());
            var contById = (await t3Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());
            var avById = (await t4Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());
            var liqById = (await t5Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());
            var adelById = (await t6Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.ToList());
            var cfById = (await t7Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.ToList());
            var ampById = (await t9Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());
            var metasById = (await t10Task).GroupBy(x => x.IdProyecto).ToDictionary(g => g.Key, g => g.First());

            var result = new List<SspProjectPayload>(generales.Count);
            var seenCuis = new HashSet<string>(StringComparer.Ordinal);
            var descartadosInactivos = 0;

            foreach (var g in generales)
            {
                var cuiStr = g.CodigoUnificado?.ToString(CultureInfo.InvariantCulture)?.Trim();
                if (string.IsNullOrWhiteSpace(cuiStr) || !Cui.TryCreate(cuiStr, out _))
                    continue;

                if (!seenCuis.Add(cuiStr))
                    continue;

                finById.TryGetValue(g.IdProyecto, out var fin);
                contById.TryGetValue(g.IdProyecto, out var cont);
                avById.TryGetValue(g.IdProyecto, out var av);
                liqById.TryGetValue(g.IdProyecto, out var liq);

                if (!EsProyectoActivoSsp(fin, av, liq))
                {
                    descartadosInactivos++;
                    continue;
                }

                adelById.TryGetValue(g.IdProyecto, out var adelantos);
                cfById.TryGetValue(g.IdProyecto, out var cartasFianza);
                ampById.TryGetValue(g.IdProyecto, out var amp);
                metasById.TryGetValue(g.IdProyecto, out var metas);

                result.Add(MapToSspProjectPayload(
                    cuiStr, g, fin, cont, av, liq, adelantos, cartasFianza, amp, metas, fechaCorte));
            }

            logger.LogInformation(
                "SspMonitoreoSspClient: {Activos} proyectos activos consolidados desde SSP-MVCS (total CUIs={Total}, descartados inactivos/cerrados={Descartados}).",
                result.Count, seenCuis.Count, descartadosInactivos);

            if (result.Count > 0)
            {
                memoryCache.Set(CacheKey, result, CacheTtl);
            }

            return result;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SspMonitoreoSspClient: error consultando la API oficial SSP-MVCS; retornando lista vacía.");
            return [];
        }
        finally
        {
            CacheLock.Release();
        }
    }

    public async Task<SspProjectPayload?> FetchProjectByCuiAsync(string cui, CancellationToken ct = default)
    {
        if (!HasConfiguredCredentials())
            return null;

        var all = await FetchProjectsAsync(null, ct);
        return all.FirstOrDefault(p => string.Equals(p.Cui, cui?.Trim(), StringComparison.Ordinal));
    }

    public static string DetermineCulminaAnioVigente(
        string etapaCodigo,
        string estadoCodigo,
        decimal? fisReal,
        decimal? fisProg,
        DateOnly? fechaTermino,
        int anioVigente)
    {
        var estadoNorm = (estadoCodigo ?? string.Empty).Trim().ToUpperInvariant();
        if (estadoNorm.Contains("PARALIZ", StringComparison.Ordinal)
            || estadoNorm.Contains("SUSPEND", StringComparison.Ordinal))
            return "No";

        if (etapaCodigo is "FICHA_TECNICA" or "EXPEDIENTE_TECNICO")
            return fechaTermino.HasValue && fechaTermino.Value.Year <= anioVigente ? "Sí" : "Duda";

        if (fechaTermino.HasValue && fechaTermino.Value.Year > anioVigente)
            return "No";

        if (fisReal.HasValue && fisReal.Value >= 95m)
            return "Sí";

        if (fisReal.HasValue && fisProg.HasValue && (fisProg.Value - fisReal.Value) > 15m)
            return "Duda";

        return fechaTermino.HasValue && fechaTermino.Value.Year <= anioVigente ? "Sí" : "Duda";
    }

    private bool HasConfiguredCredentials()
    {
        var opts = optionsAccessor.Value;
        return !string.IsNullOrWhiteSpace(opts.Usuario)
            && !string.IsNullOrWhiteSpace(opts.Clave)
            && !opts.Usuario.StartsWith("CONFIGURAR_", StringComparison.OrdinalIgnoreCase)
            && !opts.Clave.StartsWith("CONFIGURAR_", StringComparison.OrdinalIgnoreCase);
    }

    private static SspProjectPayload MapToSspProjectPayload(
        string cui,
        SspProyectoDatosGeneralesDto g,
        SspProyectoFinanciamientoDto? fin,
        SspProyectoContratoDto? cont,
        SspProyectoAvanceSeguimientoDto? av,
        SspProyectoLiquidacionDto? liq,
        List<SspProyectoAdelantoDto>? adelantos,
        List<SspProyectoCartaFianzaDto>? cartasFianza,
        SspProyectoAmpliacionPresupuestoDto? amp,
        SspProyectoMetaSaneamientoDto? metas,
        DateOnly fechaCorte)
    {
        var depUpper = (g.Depa ?? "SIN_DEP").Trim().ToUpperInvariant();
        var provUpper = (g.Prov ?? depUpper).Trim().ToUpperInvariant();
        var distUpper = (g.Dist ?? provUpper).Trim().ToUpperInvariant();
        var zonaUpper = ResolveZonaGeografica(depUpper);

        // Normalización de ubigeo según doc §5.2: Trim() y separar múltiples ubigeos por coma
        var firstUbigeoRaw = (g.Ubigeo ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault() ?? string.Empty;
        var ubigeo6 = firstUbigeoRaw.Length >= 6
            ? firstUbigeoRaw[..6]
            : firstUbigeoRaw.PadLeft(6, '0');

        // Conversión UTM (Zona 17/18/19 Sur) -> WGS84 Lat/Lng
        var (lat, lng) = ConvertUtmPeruToWgs84(g.DCoordenada1, g.DCoordenada2, g.VCuadrante);

        var uoCodigo = InferUnidadOperativa(g.Subprograma, depUpper, g.NomProyecto);
        var etapaCodigo = MapEtapa(g.TipoProyecto, av?.Estado, av?.SubEstado);
        var modalidadCodigo = MapModalidad(g.ModalidadFinanciamiento, cont?.TipoEjecuccion, cont?.ConvenioNe);
        // EXCLUSIÓN TEMPORAL: No se clasifica como PARALIZADA con lógica de paralizados mientras el módulo SSP está en modificación
        var estadoCodigo = MapEstadoSinParalizados(av?.Estado, av?.SubEstado, av?.EstadoEjecucion);

        var costoInversion = fin?.CostoActual ?? fin?.MontoConvenio ?? cont?.MontoContratado ?? 0m;
        var pia = fin?.MontoPorPia ?? 0m;
        var pim = fin?.PimAnioActual ?? 0m;
        var dev = fin?.DevengadoAnioActual ?? 0m;
        var devAcum = fin?.DevengadoAcumulado ?? dev;

        var cnxAgua = (int)Math.Round((metas?.NuevasConexionesDomiciliariasAgua ?? 0m) + (metas?.RehabilitadasConexionesDomiciliariasAgua ?? 0m));
        var cnxUbs = (int)Math.Round((metas?.NuevasUbsYAlcantarillado ?? 0m) + (metas?.RehabilitadaUbsYAlcantarillado ?? 0m));
        int? totalConex = (cnxAgua + cnxUbs) > 0 ? cnxAgua + cnxUbs : null;

        var fisReal = av?.AvanceFisicoEjecutado is { } fr ? Math.Clamp(Math.Round(fr, 2), 0m, 100m) : (decimal?)null;
        var fisProg = av?.AvanceFisicoProgramado is { } fp ? Math.Clamp(Math.Round(fp, 2), 0m, 100m) : (decimal?)null;
        var fechaTermino = ToDateOnly(av?.FechaFinProbable ?? av?.FechaFinContractualFormula ?? av?.FechaFinReal);

        var nombreCorto = !string.IsNullOrWhiteSpace(g.Ccpp)
            ? g.Ccpp.Split(',')[0].Trim()
            : (!string.IsNullOrWhiteSpace(g.Dist) ? g.Dist.Trim() : (g.NomProyecto ?? cui));

        var estadoSituacionalLimpio = SanitizeNarrative(av?.EstadoSituacional);
        var accionesLimpias = SanitizeNarrative(av?.Acciones);

        var nearestCf = cartasFianza?
            .Where(c => c.FechaFin.HasValue)
            .OrderBy(c => c.FechaFin)
            .FirstOrDefault();

        // ContratoJson consolida el contrato real obra/supervisión + metadatos ricos del SSP (tipos 1..10)
        var contratoPayload = new
        {
            ejecutor = cont?.Empresa ?? "—",
            supervisor = cont?.EmpresaSupervisor ?? av?.SupervisorDesignado ?? "—",
            montoContratado = cont?.MontoContratado ?? 0m,
            montoSupervision = cont?.MontoContratadoSupervisor ?? 0m,
            nroContrato = cont?.NroContrato,
            nroContratoSupervisor = cont?.NroContratoSupervisor,
            tipoEjecucion = cont?.TipoEjecuccion,
            tipoEmpresa = cont?.TipoEmpresa,
            integrantes = cont?.Integrantes,
            tipoEmpresaSupervisor = cont?.TipoEmpresaSupervisor,
            integrantesSupervisor = cont?.IntegrantesSupervisor,
            convenioNE = cont?.ConvenioNe,
            fechaConvenio = ToDateString(cont?.FechaConvenio),
            fechaInicio = ToDateString(av?.FechaInicio ?? cont?.FechaFirmaContrato),
            fechaTermino = fechaTermino?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
            montoAdicionales = amp?.MontoPresupuestoAmpliado ?? 0m,
            cartaFianzaVencimiento = ToDateString(nearestCf?.FechaFin),
            ssp = new
            {
                idProyecto = g.IdProyecto,
                codSnip = g.CodSnip,
                subsector = g.Subsector,
                subprograma = g.Subprograma,
                anio = g.Anio,
                unidadEjecutora = g.UnidadEjecutora,
                ubigeoCcpp = firstUbigeoRaw,
                centroPoblado = g.Ccpp,
                modalidadFinanciamiento = g.ModalidadFinanciamiento,
                tipoProyecto = g.TipoProyecto,
                ambito = g.Ambito,
                flagEmergencia = g.FlagEmergencia,
                flagReconstruccion = g.FlagReconstruccion,
                residenteObra = av?.ResidenteObra,
                supervisorDesignado = av?.SupervisorDesignado,
                plazoEjecucion = av?.PlazoEjecucion,
                totalAmpliacionDias = av?.TotalAmpliacionDias ?? amp?.DiasPlazoAmpliado,
                estadoEjecucion = av?.EstadoEjecucion,
                estadoSituacional = estadoSituacionalLimpio,
                acciones = accionesLimpias,
                monitores = av?.Monitores,
                fechaEntregaTerreno = ToDateString(av?.FechaEntregaTerreno),
                fechaFinReal = ToDateString(av?.FechaFinReal),
                fechaRecepcion = ToDateString(av?.FechaRecepcion),
                fechaUltimoCambioEstado = ToDateString(av?.FechaUltimoCambioEstado),
                montoConvenio = fin?.MontoConvenio,
                devengadoAcumulado = devAcum,
                transferenciaOEEE = fin?.TransferenciaOeee,
                nroConvenio = fin?.NroConvenio,
                nroSegunDecretos = fin?.NroSegunDecretos,
                fechaSegunDecretos = fin?.FechaSegunDecretos,
                estadoPIP = fin?.EstadoPip,
                liquidacion = liq is null ? null : new
                {
                    liq.Resolucion,
                    fechaAprobacionLiquidacion = ToDateString(liq.FechaAprobacionLiquidacion),
                    liq.MontoLiquidacion,
                    liq.ResolucionSupervision,
                    fechaAprobacionLiqSupervision = ToDateString(liq.FechaAprobacionLiqSupervision),
                    liq.MontoLiqSupervision,
                    liq.TipoReceptora,
                    liq.UnidadReceptora,
                    fechaFinalEntregaObraOperacion = ToDateString(liq.FechaFinalEntregaObraOperacion),
                    fechaFormatoSNIP14 = ToDateString(liq.FechaFormatoSnip14),
                    liq.Formato
                },
                adelantos = (adelantos ?? []).Select(a => new
                {
                    fechaAdelanto = ToDateString(a.FechaAdelanto),
                    a.TipoAdelanto,
                    a.NroAdelanto,
                    a.Monto
                }).ToList(),
                cartasFianza = (cartasFianza ?? []).Select(cf => new
                {
                    cf.EntidadFinanciera,
                    cf.NroCf,
                    cf.TipoCf,
                    fechaInicio = ToDateString(cf.FechaInicio),
                    fechaFin = ToDateString(cf.FechaFin),
                    cf.Monto,
                    cf.Porcentaje,
                    cf.FlagVerificado,
                    cf.TipoAccion,
                    cf.DiasRestante,
                    fechaRenovacion = ToDateString(cf.FechaRenovacion)
                }).ToList(),
                ampliaciones = amp is null ? null : new
                {
                    amp.NumeroSuspensiones,
                    amp.NumeroAmpliaciones,
                    amp.DiasPlazoAmpliado,
                    amp.NumeroPresupuestosAdicionales,
                    amp.MontoPresupuestoAmpliado,
                    amp.NumeroPresupuestosDeductivos,
                    amp.MontoPresupuestoDeductivo
                },
                metasSaneamiento = metas is null ? null : new
                {
                    metas.NuevasConexionesDomiciliariasAgua,
                    metas.RehabilitadasConexionesDomiciliariasAgua,
                    metas.NuevasUbsYAlcantarillado,
                    metas.RehabilitadaUbsYAlcantarillado,
                    metas.NuevasPtapAlcantarillado,
                    metas.RehabilitadasPtapAlcantarillado,
                    metas.NuevasPtach,
                    metas.RehabilitadasPtach
                }
            }
        };

        var contratoJson = JsonSerializer.Serialize(contratoPayload, JsonOutOptions);
        var hitos = BuildHitosFromSspDates(cui, cont, av, liq);

        var presupuestoSiaf = new MefPresupuestoPayload(
            Cui: cui,
            Anio: (short)fechaCorte.Year,
            Mes: 0,
            Pia: pia,
            Pim: pim,
            Certificado: 0m,
            Comprometido: 0m,
            Devengado: dev,
            Girado: 0m,
            EstadoSsi: fin?.EstadoPip ?? av?.Estado ?? "ACTIVO",
            FechaCorte: fechaCorte);

        return new SspProjectPayload(
            Cui: cui,
            NombreOficial: (g.NomProyecto ?? $"Proyecto {cui}").Trim(),
            UnidadSspCodigo: uoCodigo,
            EtapaCodigo: etapaCodigo,
            ModalidadCodigo: modalidadCodigo,
            EstadoCodigo: estadoCodigo,
            CodigoUbigeo: ubigeo6,
            Departamento: depUpper,
            Provincia: provUpper,
            Distrito: distUpper,
            ZonaGeografica: zonaUpper,
            Beneficiarios: g.PoblacionSnip is > 0 ? g.PoblacionSnip : null,
            Conexiones: totalConex,
            CostoInversion: costoInversion,
            DeficitEstimado: Math.Max(0m, costoInversion - devAcum),
            AvanceFisicoReal: fisReal,
            AvanceFisicoProg: fisProg,
            RitmoSemanal: null,
            FechaTerminoVigente: fechaTermino,
            ContratoJson: contratoJson,
            FechaCorte: fechaCorte,
            Hitos: hitos,
            CurvaS: null,
            NombreCorto: nombreCorto,
            Latitud: lat,
            Longitud: lng,
            PresupuestoSiaf: presupuestoSiaf);
    }

    private static List<SspHitoPayload> BuildHitosFromSspDates(
        string cui,
        SspProyectoContratoDto? cont,
        SspProyectoAvanceSeguimientoDto? av,
        SspProyectoLiquidacionDto? liq)
    {
        var hitos = new List<SspHitoPayload>();

        void AddIfDate(string code, string tipo, string desc, DateTime? prog, DateTime? real)
        {
            var pDate = ToDateOnly(prog ?? real);
            if (!pDate.HasValue) return;
            var rDate = ToDateOnly(real);
            hitos.Add(new SspHitoPayload(
                CodigoHito: $"{cui}-{code}",
                TipoHito: tipo,
                Descripcion: desc,
                FechaProgramada: pDate.Value,
                FechaReal: rDate,
                EstadoHito: rDate.HasValue ? "Cumplido" : "Pendiente"));
        }

        AddIfDate("H1", "P", "Firma de contrato de obra", cont?.FechaFirmaContrato, cont?.FechaFirmaContrato);
        AddIfDate("H2", "T", "Entrega de terreno", av?.FechaEntregaTerreno, av?.FechaEntregaTerreno);
        AddIfDate("H3", "T", "Inicio de ejecución de obra", av?.FechaInicioEstimado ?? av?.FechaInicio, av?.FechaInicio);
        AddIfDate("H4", "T", "Término contractual / real de obra", av?.FechaFinContractualFormula ?? av?.FechaFinProbable, av?.FechaFinReal);
        AddIfDate("H5", "T", "Recepción de obra", av?.FechaRecepcion, av?.FechaRecepcion);
        AddIfDate("H6", "P", "Aprobación de liquidación de obra", liq?.FechaAprobacionLiquidacion, liq?.FechaAprobacionLiquidacion);

        return hitos;
    }

    /// <summary>
    /// Convierte coordenadas UTM (WGS84 Hemisferio Sur, zonas 17/18/19 de Perú) a Latitud/Longitud WGS84 (EPSG:4326).
    /// </summary>
    public static (double? Lat, double? Lng) ConvertUtmPeruToWgs84(decimal? eastingDec, decimal? northingDec, string? cuadrante)
    {
        if (!eastingDec.HasValue || !northingDec.HasValue) return (null, null);

        var easting = (double)eastingDec.Value;
        var northing = (double)northingDec.Value;

        // Si ya vinieran en grados WGS84 (Perú: lat -19..0, lng -82..-68)
        if (easting is >= -82 and <= -68 && northing is >= -19 and <= 0.5)
            return (Math.Round(northing, 6), Math.Round(easting, 6));
        if (easting is >= -19 and <= 0.5 && northing is >= -82 and <= -68)
            return (Math.Round(easting, 6), Math.Round(northing, 6));

        // Si Norte/Este vinieran invertidos en el registro SSP (Norte ~7.5M-10.1M, Este ~100k-900k)
        if (easting is >= 7_500_000 and <= 10_100_000 && northing is >= 100_000 and <= 900_000)
            (easting, northing) = (northing, easting);

        if (easting < 100_000 || easting > 900_000 || northing < 7_500_000 || northing > 10_100_000)
            return (null, null);

        var zone = 18;
        if (!string.IsNullOrWhiteSpace(cuadrante))
        {
            var digits = new string(cuadrante.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var z) && z is >= 17 and <= 19)
                zone = z;
        }

        const double a = 6378137.0;
        const double e2 = 0.00669437999014;
        const double ePrime2 = e2 / (1.0 - e2);
        const double k0 = 0.9996;

        var x = easting - 500000.0;
        var y = northing - 10000000.0; // Hemisferio Sur

        var m = y / k0;
        var mu = m / (a * (1.0 - e2 / 4.0 - 3.0 * e2 * e2 / 64.0 - 5.0 * e2 * e2 * e2 / 256.0));
        var e1 = (1.0 - Math.Sqrt(1.0 - e2)) / (1.0 + Math.Sqrt(1.0 - e2));

        var j1 = 3.0 * e1 / 2.0 - 27.0 * Math.Pow(e1, 3) / 32.0;
        var j2 = 21.0 * e1 * e1 / 16.0 - 55.0 * Math.Pow(e1, 4) / 32.0;
        var j3 = 151.0 * Math.Pow(e1, 3) / 96.0;
        var j4 = 1097.0 * Math.Pow(e1, 4) / 512.0;

        var fp = mu + j1 * Math.Sin(2 * mu) + j2 * Math.Sin(4 * mu) + j3 * Math.Sin(6 * mu) + j4 * Math.Sin(8 * mu);
        var sinFp = Math.Sin(fp);
        var cosFp = Math.Cos(fp);
        var tanFp = Math.Tan(fp);

        var c1 = ePrime2 * cosFp * cosFp;
        var t1 = tanFp * tanFp;
        var r1 = a * (1.0 - e2) / Math.Pow(1.0 - e2 * sinFp * sinFp, 1.5);
        var n1 = a / Math.Sqrt(1.0 - e2 * sinFp * sinFp);
        var d = x / (n1 * k0);

        var q1 = n1 * tanFp / r1;
        var q2 = d * d / 2.0;
        var q3 = (5.0 + 3.0 * t1 + 10.0 * c1 - 4.0 * c1 * c1 - 9.0 * ePrime2) * Math.Pow(d, 4) / 24.0;
        var q4 = (61.0 + 90.0 * t1 + 298.0 * c1 + 45.0 * t1 * t1 - 252.0 * ePrime2 - 3.0 * c1 * c1) * Math.Pow(d, 6) / 720.0;
        var latRad = fp - q1 * (q2 - q3 + q4);

        var q5 = d;
        var q6 = (1.0 + 2.0 * t1 + c1) * Math.Pow(d, 3) / 6.0;
        var q7 = (5.0 - 2.0 * c1 + 28.0 * t1 - 3.0 * c1 * c1 + 8.0 * ePrime2 + 24.0 * t1 * t1) * Math.Pow(d, 5) / 120.0;
        var lonOrigin = (zone - 1) * 6.0 - 180.0 + 3.0;
        var lngDeg = lonOrigin + (q5 - q6 + q7) / cosFp * (180.0 / Math.PI);
        var latDeg = latRad * (180.0 / Math.PI);

        if (latDeg is < -19.5 or > 0.5 || lngDeg is < -82.5 or > -68.0)
            return (null, null);

        return (Math.Round(latDeg, 6), Math.Round(lngDeg, 6));
    }

    public static string? SanitizeNarrative(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var withBreaks = HtmlBreakRegex().Replace(raw, "\n");
        var stripped = HtmlTagRegex().Replace(withBreaks, string.Empty);
        var normalized = stripped.Replace("\r\n", "\n").Replace("\r", "\n").Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static DateOnly? ToDateOnly(DateTime? dt) =>
        dt.HasValue ? DateOnly.FromDateTime(dt.Value) : null;

    private static string? ToDateString(DateTime? dt) =>
        dt.HasValue ? dt.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    private static bool IsAmazoniaDepartment(string depUpper) =>
        depUpper is "AMAZONAS" or "LORETO" or "UCAYALI" or "SAN MARTIN" or "SAN MARTÍN" or "MADRE DE DIOS";

    private static bool IsCostaDepartment(string depUpper) =>
        depUpper is "TUMBES" or "PIURA" or "LAMBAYEQUE" or "LA LIBERTAD" or "LIMA" or "CALLAO" or "PROVINCIA CONSTITUCIONAL DEL CALLAO" or "ICA" or "AREQUIPA" or "MOQUEGUA" or "TACNA";

    public static string ResolveZonaGeografica(string? depUpper)
    {
        var norm = (depUpper ?? string.Empty).Trim().ToUpperInvariant();
        if (IsAmazoniaDepartment(norm)) return "SELVA";
        if (IsCostaDepartment(norm)) return "COSTA";
        return "SIERRA";
    }

    private static string InferUnidadOperativa(string? subprograma, string depUpper, string? nombre)
    {
        var txt = $"{subprograma} {nombre}".ToUpperInvariant();
        if (txt.Contains("PIASAR")) return "PIASAR";
        if (txt.Contains("AMAZONIA") || txt.Contains("AMAZONÍA") || IsAmazoniaDepartment(depUpper)) return "AMAZONIA_RURAL";
        return "UTP";
    }

    private static bool EsProyectoActivoSsp(
        SspProyectoFinanciamientoDto? fin,
        SspProyectoAvanceSeguimientoDto? av,
        SspProyectoLiquidacionDto? liq)
    {
        if (liq is not null && (liq.FechaFormatoSnip14.HasValue || liq.FechaAprobacionLiquidacion.HasValue))
            return false;

        var estadoPip = (fin?.EstadoPip ?? string.Empty).Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(estadoPip))
        {
            if (estadoPip.Contains("DESACTIV") || estadoPip.Contains("INACTIV") || estadoPip.Contains("CERRAD"))
                return false;

            if (!estadoPip.Contains("ACTIV") && !estadoPip.Contains("VIABL"))
                return false;
        }

        var estadoTxt = $"{av?.Estado} {av?.SubEstado} {av?.EstadoEjecucion}".ToUpperInvariant();
        if (estadoTxt.Contains("CONCLUID") ||
            estadoTxt.Contains("CULMINAD") ||
            estadoTxt.Contains("LIQUIDAD") ||
            estadoTxt.Contains("RECEPCIONAD") ||
            estadoTxt.Contains("CERRAD") ||
            estadoTxt.Contains("DESACTIVAD") ||
            estadoTxt.Contains("ANULAD") ||
            estadoTxt.Contains("CANCELAD") ||
            estadoTxt.Contains("FINALIZAD") ||
            estadoTxt.Contains("INACTIV") ||
            estadoTxt.Contains("CONVENIO RESUELTO") ||
            estadoTxt.Contains("CONTRATO RESUELTO") ||
            estadoTxt.Contains("TRANSFERENCIA") ||
            estadoTxt.Contains("POST EJECUCI"))
        {
            return false;
        }

        return true;
    }

    private static string MapEtapa(string? tipoProyecto, string? estado, string? subEstado)
    {
        var txt = $"{tipoProyecto} {estado} {subEstado}".ToUpperInvariant();
        if (txt.Contains("SALDO"))
        {
            return txt.Contains("EXPEDIENTE") ? "OBRA_EXPEDIENTE_SALDO" : "OBRA_SALDO";
        }
        if (txt.Contains("LIQUID") || txt.Contains("CONCLUID") || txt.Contains("RECEPC")) return "CIERRE";
        if (txt.Contains("EXPEDIENTE")) return "EXPEDIENTE_TECNICO";
        if (txt.Contains("FICHA") || txt.Contains("PERFIL") || txt.Contains("ESTUDIO")) return "FICHA_TECNICA";
        return "EJECUCION_OBRA";
    }

    private static string MapModalidad(string? modFin, string? tipoEjec, string? convenioNe)
    {
        var txt = $"{modFin} {tipoEjec} {convenioNe}".ToUpperInvariant();
        if (txt.Contains("NUCLEO") || txt.Contains("NÚCLEO") || !string.IsNullOrWhiteSpace(convenioNe)) return "NUCLEO_EJECUTOR";
        return "CONTRATA";
    }

    private static string MapEstadoSinParalizados(string? estado, string? subEstado, string? estadoEjecucion)
    {
        var txt = $"{estado} {subEstado} {estadoEjecucion}".ToUpperInvariant();
        if (txt.Contains("SUSPEND") || txt.Contains("SUSPENS")) return "SUSPENDIDA";
        if (txt.Contains("ELABORACI") || txt.Contains("FORMULACI")) return "EN_ELABORACION";
        return "EN_EJECUCION";
    }
}

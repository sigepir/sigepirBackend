using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Despachador de las 22 tablas maestras normalizadas en [Cfg] (LI-OTI.001 §3.6, sin tabla genérica)
/// y servicio de administración de parámetros globales, escalas OECE y anticipaciones.
/// </summary>
public sealed class CatalogoAndParametroService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    TimeProvider timeProvider) : ICatalogoQueryService, IParametroService
{
    private static readonly string[] AllMasterCodes =
    [
        "tipos-unidad", "etapas-proyecto", "modalidades-ejecucion", "estados-proyecto",
        "metas-priorizadas", "categorias-riesgo", "niveles-riesgo", "estados-riesgo",
        "estrategias-riesgo", "componentes-obra", "origenes-riesgo", "tipos-evidencia",
        "formatos-reporte", "tipos-exportacion", "mecanismos-fuente", "estados-lote",
        "estados-conciliacion", "acciones-priorizacion"
    ];

    public async Task<CatalogosLoteDto> GetAllAsync(CancellationToken ct = default)
    {
        var maestras = new Dictionary<string, IReadOnlyList<CatalogoItemDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (var code in AllMasterCodes)
        {
            maestras[code] = await GetByCodeAsync(code, ct);
        }

        var unidades = await GetUnidadesOrganicasAsync(ct);
        var escalas = await GetEscalasRiesgoAsync(ct);
        var alertas = await GetTiposAlertaAsync(ct);

        return new CatalogosLoteDto(maestras, unidades, escalas, alertas);
    }

    public async Task<IReadOnlyList<CatalogoItemDto>> GetByCodeAsync(string codigo, CancellationToken ct = default)
    {
        var key = (codigo ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "tipos-unidad" => await db.TiposUnidad.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo)
                .Select(x => new CatalogoItemDto(x.TipoUnidadId, x.Codigo, x.Descripcion, 10)).ToListAsync(ct),
            "etapas-proyecto" => await db.EtapasProyecto.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.EtapaProyectoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "modalidades-ejecucion" => await db.ModalidadesEjecucion.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.ModalidadEjecucionId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "estados-proyecto" => await db.EstadosProyecto.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.EstadoProyectoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "metas-priorizadas" => await db.MetasPriorizadas.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.MetaPriorizadaId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "categorias-riesgo" => await db.CategoriasRiesgo.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.CategoriaRiesgoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "niveles-riesgo" => await db.NivelesRiesgo.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.NivelRiesgoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "estados-riesgo" => await db.EstadosRiesgo.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.EstadoRiesgoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "estrategias-riesgo" => await db.EstrategiasRiesgo.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.EstrategiaRiesgoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "componentes-obra" => await db.ComponentesObra.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.ComponenteObraId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "origenes-riesgo" => await db.OrigenesRiesgo.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.OrigenRiesgoId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "tipos-evidencia" => await db.TiposEvidencia.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.TipoEvidenciaId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "formatos-reporte" => await db.FormatosReporte.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.FormatoReporteId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "tipos-exportacion" => await db.TiposExportacion.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
                .Select(x => new CatalogoItemDto(x.TipoExportacionId, x.Codigo, x.Descripcion, x.OrdenVisual)).ToListAsync(ct),
            "mecanismos-fuente" => await db.MecanismosFuente.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo)
                .Select(x => new CatalogoItemDto(x.MecanismoFuenteId, x.Codigo, x.Descripcion, 10)).ToListAsync(ct),
            "estados-lote" => await db.EstadosLote.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo)
                .Select(x => new CatalogoItemDto(x.EstadoLoteId, x.Codigo, x.Descripcion, 10)).ToListAsync(ct),
            "estados-conciliacion" => await db.EstadosConciliacion.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo)
                .Select(x => new CatalogoItemDto(x.EstadoConciliacionId, x.Codigo, x.Descripcion, 10)).ToListAsync(ct),
            "acciones-priorizacion" => await db.AccionesPriorizacion.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo)
                .Select(x => new CatalogoItemDto(x.AccionPriorizacionId, x.Codigo, x.Descripcion, 10)).ToListAsync(ct),
            _ => throw new NotFoundException("Catálogo maestro", codigo ?? string.Empty)
        };
    }

    public async Task<IReadOnlyList<UnidadOrganicaDto>> GetUnidadesOrganicasAsync(CancellationToken ct = default)
        => await db.UnidadesOrganicas.AsNoTracking()
            .Include(u => u.TipoUnidad)
            .Where(u => u.Activo)
            .OrderBy(u => u.UnidadOrganicaId)
            .Select(u => new UnidadOrganicaDto(
                u.UnidadOrganicaId, u.Codigo, u.Nombre, u.Sigla,
                u.TipoUnidad != null ? u.TipoUnidad.Codigo : string.Empty,
                u.UnidadOrganicaIdPadre, u.EsUnidadConsulta))
            .ToListAsync(ct);

    public async Task<EscalasRiesgoDto> GetEscalasRiesgoAsync(CancellationToken ct = default)
    {
        var prob = await db.EscalasProbabilidad.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
            .Select(x => new EscalaValorDto(x.EscalaProbabilidadId, x.Codigo, x.Etiqueta, x.ValorNumerico, x.ValorOeceBase, x.OrdenVisual))
            .ToListAsync(ct);

        var imp = await db.EscalasImpacto.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.OrdenVisual)
            .Select(x => new EscalaValorDto(x.EscalaImpactoId, x.Codigo, x.Etiqueta, x.ValorNumerico, x.ValorOeceBase, x.OrdenVisual))
            .ToListAsync(ct);

        var umbral = await db.UmbralesRiesgo.AsNoTracking()
            .Where(x => x.Activo && x.FechaFinVigencia == null)
            .OrderByDescending(x => x.FechaInicioVigencia)
            .FirstOrDefaultAsync(ct)
            ?? new UmbralRiesgo { UmbralRiesgoId = 1, Codigo = "OECE_VIGENTE", CorteBajaMax = 0.050m, CorteAltaMin = 0.180m, FechaInicioVigencia = new DateOnly(2026, 1, 1) };

        return new EscalasRiesgoDto(prob, imp, new UmbralRiesgoDto(umbral.UmbralRiesgoId, umbral.Codigo, umbral.CorteBajaMax, umbral.CorteAltaMin, umbral.FechaInicioVigencia));
    }

    public async Task<IReadOnlyList<TipoAlertaDto>> GetTiposAlertaAsync(CancellationToken ct = default)
        => await db.TiposAlerta.AsNoTracking()
            .Include(t => t.ReglaAlerta)
            .Where(t => t.Activo)
            .OrderBy(t => t.Codigo)
            .Select(t => new TipoAlertaDto(
                t.TipoAlertaId, t.Codigo, t.Titulo, t.Descripcion,
                t.ReglaAlerta != null ? t.ReglaAlerta.Severidad : t.SeveridadDefecto,
                t.ReglaAlerta == null || t.ReglaAlerta.Habilitada,
                t.ImplementadaFront))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UbigeoDto>> GetUbigeoCascadeAsync(string? dep, string? prov, CancellationToken ct = default)
    {
        var q = db.Ubigeos.AsNoTracking().Where(u => u.Activo);
        if (!string.IsNullOrWhiteSpace(dep)) q = q.Where(u => u.Departamento == dep.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(prov)) q = q.Where(u => u.Provincia == prov.Trim().ToUpperInvariant());

        return await q.OrderBy(u => u.Departamento).ThenBy(u => u.Provincia).ThenBy(u => u.Distrito)
            .Select(u => new UbigeoDto(u.UbigeoId, u.CodigoUbigeo, u.Departamento, u.Provincia, u.Distrito, u.ZonaGeografica))
            .ToListAsync(ct);
    }

    public async Task<ParametrosConfigDto> GetConfigAsync(CancellationToken ct = default)
    {
        var parametros = await db.Parametros.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Clave)
            .Select(p => new ParametroDto(p.ParametroId, p.Clave, p.Valor, p.TipoValor, p.Ambito, p.Descripcion, p.VersionRegistro))
            .ToListAsync(ct);

        var escalas = await GetEscalasRiesgoAsync(ct);

        var anticipaciones = await db.AnticipacionesAlerta.AsNoTracking()
            .Include(a => a.UnidadOrganica)
            .Include(a => a.ProyectoGestion)
            .Where(a => a.Activo)
            .Select(a => new AnticipacionAlertaDto(
                a.AnticipacionAlertaId,
                a.UnidadOrganicaId,
                a.UnidadOrganica != null ? a.UnidadOrganica.Codigo : null,
                a.ProyectoGestionId,
                a.ProyectoGestion != null ? a.ProyectoGestion.Cui : null,
                a.DiasHito,
                a.DiasAccion))
            .ToListAsync(ct);

        var categorias = await GetByCodeAsync("categorias-riesgo", ct);

        return new ParametrosConfigDto(parametros, escalas, anticipaciones, categorias);
    }

    public async Task<ParametrosConfigDto> UpdateConfigAsync(UpdateParametrosRequest request, CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        if (request.Parametros is not null)
        {
            var keys = request.Parametros.Keys.ToList();
            var existing = await db.Parametros.Where(p => keys.Contains(p.Clave)).ToListAsync(ct);

            foreach (var p in existing)
            {
                var newVal = request.Parametros[p.Clave];
                if (p.Valor == newVal) continue;

                db.ParametroHistoriales.Add(new ParametroHistorial
                {
                    ParametroId = p.ParametroId,
                    ValorAnterior = p.Valor,
                    ValorNuevo = newVal,
                    Motivo = request.Motivo ?? "Actualización desde Parámetros",
                    UsuarioId = currentUser.UsuarioId,
                    FechaCreacion = now
                });

                p.Valor = newVal;
            }
        }

        if (request.EscalasProbabilidad is not null)
        {
            var escalas = await db.EscalasProbabilidad.ToListAsync(ct);
            foreach (var e in escalas)
            {
                if (request.EscalasProbabilidad.TryGetValue(e.Codigo, out var v)
                    || request.EscalasProbabilidad.TryGetValue(e.Etiqueta, out v))
                {
                    if (v <= 0 || v > 1) throw new DomainRuleException("ESCALA_INVALIDA", $"Valor de probabilidad inválido: {v}");
                    e.ValorNumerico = v;
                }
            }
        }

        if (request.EscalasImpacto is not null)
        {
            var escalas = await db.EscalasImpacto.ToListAsync(ct);
            foreach (var e in escalas)
            {
                if (request.EscalasImpacto.TryGetValue(e.Codigo, out var v)
                    || request.EscalasImpacto.TryGetValue(e.Etiqueta, out v))
                {
                    if (v <= 0 || v > 1) throw new DomainRuleException("ESCALA_INVALIDA", $"Valor de impacto inválido: {v}");
                    e.ValorNumerico = v;
                }
            }
        }

        if (request.CorteBajaMax.HasValue && request.CorteAltaMin.HasValue)
        {
            if (request.CorteBajaMax.Value <= 0 || request.CorteBajaMax.Value >= request.CorteAltaMin.Value || request.CorteAltaMin.Value > 1)
                throw new DomainRuleException("UMBRAL_RIESGO_INVALIDO", "Debe cumplirse 0 < CorteBajaMax < CorteAltaMin <= 1.");

            var vigente = await db.UmbralesRiesgo.Where(u => u.Activo && u.FechaFinVigencia == null).FirstOrDefaultAsync(ct);
            if (vigente is not null)
            {
                vigente.CorteBajaMax = request.CorteBajaMax.Value;
                vigente.CorteAltaMin = request.CorteAltaMin.Value;
            }
            else
            {
                db.UmbralesRiesgo.Add(new UmbralRiesgo
                {
                    Codigo = $"UMBRAL_{today:yyyyMMdd}",
                    CorteBajaMax = request.CorteBajaMax.Value,
                    CorteAltaMin = request.CorteAltaMin.Value,
                    FechaInicioVigencia = today
                });
            }
        }

        if (request.Anticipaciones is not null)
        {
            foreach (var ant in request.Anticipaciones)
            {
                if (ant.DiasHito <= 0 || ant.DiasAccion <= 0)
                    throw new DomainRuleException("ANTICIPACION_INVALIDA", "Los días de anticipación deben ser mayores a 0.");

                if (!string.IsNullOrWhiteSpace(ant.UnidadCodigo))
                {
                    var uo = await db.UnidadesOrganicas.FirstOrDefaultAsync(u => u.Codigo == ant.UnidadCodigo, ct)
                        ?? throw new NotFoundException("UnidadOrganica", ant.UnidadCodigo);

                    var existing = await db.AnticipacionesAlerta
                        .FirstOrDefaultAsync(a => a.UnidadOrganicaId == uo.UnidadOrganicaId && a.ProyectoGestionId == null, ct);

                    if (existing is not null)
                    {
                        existing.DiasHito = ant.DiasHito;
                        existing.DiasAccion = ant.DiasAccion;
                    }
                    else
                    {
                        db.AnticipacionesAlerta.Add(new AnticipacionAlerta
                        {
                            UnidadOrganicaId = uo.UnidadOrganicaId,
                            DiasHito = ant.DiasHito,
                            DiasAccion = ant.DiasAccion
                        });
                    }
                }
                else if (!string.IsNullOrWhiteSpace(ant.Cui))
                {
                    var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == ant.Cui, ct)
                        ?? throw new NotFoundException("ProyectoGestion", ant.Cui);

                    var existing = await db.AnticipacionesAlerta
                        .FirstOrDefaultAsync(a => a.ProyectoGestionId == pg.ProyectoGestionId && a.UnidadOrganicaId == null, ct);

                    if (existing is not null)
                    {
                        existing.DiasHito = ant.DiasHito;
                        existing.DiasAccion = ant.DiasAccion;
                    }
                    else
                    {
                        db.AnticipacionesAlerta.Add(new AnticipacionAlerta
                        {
                            ProyectoGestionId = pg.ProyectoGestionId,
                            DiasHito = ant.DiasHito,
                            DiasAccion = ant.DiasAccion
                        });
                    }
                }
            }
        }

        if (request.NuevasCategoriasRiesgo is not null)
        {
            var maxOrden = await db.CategoriasRiesgo.Select(c => (int?)c.OrdenVisual).MaxAsync(ct) ?? 140;
            foreach (var raw in request.NuevasCategoriasRiesgo.Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                var desc = MasterTextNormalizer.ToUpperAsciiSpanish(raw);
                var cod = desc.Replace(' ', '_');
                if (cod.Length > 50) cod = cod[..50];

                var exists = await db.CategoriasRiesgo.AnyAsync(c => c.Codigo == cod || c.Descripcion == desc, ct);
                if (!exists)
                {
                    maxOrden += 10;
                    db.CategoriasRiesgo.Add(new CategoriaRiesgo
                    {
                        Codigo = cod,
                        Descripcion = desc,
                        OrdenVisual = maxOrden
                    });
                }
            }
        }

        await db.SaveChangesAsync(ct);
        parameterCache.InvalidateAll();
        return await GetConfigAsync(ct);
    }

    public async Task<EscalasRiesgoDto> RestablecerOeceAsync(CancellationToken ct = default)
    {
        var probs = await db.EscalasProbabilidad.ToListAsync(ct);
        foreach (var p in probs) p.ValorNumerico = p.ValorOeceBase;

        var imps = await db.EscalasImpacto.ToListAsync(ct);
        foreach (var i in imps) i.ValorNumerico = i.ValorOeceBase;

        var umbral = await db.UmbralesRiesgo.Where(u => u.Activo && u.FechaFinVigencia == null).FirstOrDefaultAsync(ct);
        if (umbral is not null)
        {
            umbral.CorteBajaMax = 0.050m;
            umbral.CorteAltaMin = 0.180m;
        }

        await db.SaveChangesAsync(ct);
        parameterCache.InvalidateAll();
        return await GetEscalasRiesgoAsync(ct);
    }
}

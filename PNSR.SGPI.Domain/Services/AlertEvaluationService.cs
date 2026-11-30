using PNSR.SGPI.Domain.Entities.Cfg;

namespace PNSR.SGPI.Domain.Services;

public sealed record AlertEvaluationConfig(
    DateOnly FechaCorte,
    int AnioFiscal,
    decimal UmbralLlegaFisicoPct,
    int DiasA02Alta,
    int DiasA08SinRevision,
    int DiasA16SinRespuestaUpp,
    int DiasA17PorValidar,
    int FallbackAnticipacionDias,
    UmbralRiesgo UmbralRiesgoVigente,
    IReadOnlyDictionary<long, (int DiasHito, int DiasAccion)> AnticipacionPorUnidad,
    IReadOnlyDictionary<long, (int DiasHito, int DiasAccion)> AnticipacionPorProyecto,
    IReadOnlySet<string>? ReglasHabilitadas = null);

public sealed record AlertHitoInput(
    long HitoId,
    string Descripcion,
    DateOnly FechaProgramada,
    DateOnly? FechaReal,
    string EstadoHito);

public sealed record AlertAccionInput(
    long PlanAccionId,
    string Descripcion,
    DateOnly? FechaCompromiso,
    string EstadoAccion);

public sealed record AlertRiesgoInput(
    long RiesgoId,
    string Codigo,
    long? HitoId,
    string Evento,
    decimal ProbValor,
    decimal ImpValor,
    bool Mitigable,
    string EstadoCodigo,
    string? EstadoValidacion,
    DateOnly? FechaLimite,
    DateOnly FechaRegistro,
    DateOnly? FechaActualizacion,
    IReadOnlyList<AlertAccionInput> Acciones);

public sealed record AlertContrasteInput(
    long ContrasteFuenteId,
    decimal ValorPrimario,
    decimal ValorSecundario,
    decimal DiferenciaAbs,
    decimal UmbralAplicado,
    bool SuperaUmbral,
    string EstadoConciliacionCodigo,
    string FuenteSecundariaCodigo);

public sealed record AlertProjectInput(
    long ProyectoGestionId,
    string Cui,
    long UnidadOrganicaId,
    string CulminaAnioVigente,
    bool EsMultianualSiguiente,
    decimal Pim,
    decimal Devengado,
    decimal DevengadoMensual,
    decimal? AvanceFisicoReal,
    decimal? RitmoSemanal,
    DateOnly? UltimaRevisionRiesgos,
    IReadOnlyList<AlertHitoInput> Hitos,
    IReadOnlyList<AlertRiesgoInput> Riesgos,
    IReadOnlyList<AlertContrasteInput> Contrastes);

public sealed record EvaluatedAlert(
    string TipoAlertaCodigo,
    string Severidad,
    long ProyectoGestionId,
    long? RiesgoId,
    long? PlanAccionId,
    long? HitoId,
    long? ContrasteFuenteId,
    string Texto,
    string Situacion,
    DateOnly? FechaReferencia,
    DateOnly FechaCorte,
    string ClaveDeduplicacion);

/// <summary>
/// Motor puro de evaluación de alertas tempranas:
/// 11 reglas del front (A01, A02, A04, A05, A06, A07, A08, A09, A15, A16, A17) + A18 (D3).
/// </summary>
public sealed class AlertEvaluationService(
    RiskScoringService riskScoringService,
    ProjectProjectionService projectionService)
{
    private static readonly Dictionary<string, int> SeverityOrder = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Crítica"] = 0,
        ["Alta"] = 1,
        ["Media"] = 2
    };

    public IReadOnlyList<EvaluatedAlert> EvaluateAll(
        IEnumerable<AlertProjectInput> projects,
        AlertEvaluationConfig config)
    {
        var results = new List<EvaluatedAlert>();
        var corte = config.FechaCorte;

        bool IsEnabled(string code) => config.ReglasHabilitadas is null || config.ReglasHabilitadas.Contains(code);

        int GetAnticipacion(long proyectoId, long uoId, bool isHito)
        {
            if (config.AnticipacionPorProyecto.TryGetValue(proyectoId, out var projAnt))
                return isHito ? projAnt.DiasHito : projAnt.DiasAccion;
            if (config.AnticipacionPorUnidad.TryGetValue(uoId, out var uoAnt))
                return isHito ? uoAnt.DiasHito : uoAnt.DiasAccion;
            return config.FallbackAnticipacionDias;
        }

        foreach (var p in projects)
        {
            var activeRisks = p.Riesgos.Where(r => riskScoringService.IsActiveRisk(r.EstadoCodigo)).ToList();

            // A01 y A02: Hitos vencidos y por vencer
            foreach (var h in p.Hitos)
            {
                if (h.EstadoHito.Equals("Cumplido", StringComparison.OrdinalIgnoreCase) || h.FechaReal.HasValue)
                    continue;

                var d = projectionService.DiffDays(h.FechaProgramada, corte);
                var linkedRisk = activeRisks.FirstOrDefault(r => r.HitoId == h.HitoId);

                if (d < 0 && IsEnabled("A01"))
                {
                    var absD = Math.Abs(d);
                    results.Add(new EvaluatedAlert(
                        "A01", "Crítica", p.ProyectoGestionId, linkedRisk?.RiesgoId, null, h.HitoId, null,
                        h.Descripcion,
                        $"Vencido hace {absD} {(absD == 1 ? "día" : "días")}",
                        h.FechaProgramada, corte,
                        $"A01:{p.ProyectoGestionId}:H{h.HitoId}"));
                }
                else if (d >= 0 && d <= GetAnticipacion(p.ProyectoGestionId, p.UnidadOrganicaId, isHito: true) && IsEnabled("A02"))
                {
                    var sev = d <= config.DiasA02Alta ? "Alta" : "Media";
                    var sit = d == 0 ? "Vence hoy" : $"Vence en {d} {(d == 1 ? "día" : "días")}";
                    results.Add(new EvaluatedAlert(
                        "A02", sev, p.ProyectoGestionId, linkedRisk?.RiesgoId, null, h.HitoId, null,
                        h.Descripcion, sit, h.FechaProgramada, corte,
                        $"A02:{p.ProyectoGestionId}:H{h.HitoId}"));
                }
            }

            // A04: Podría no culminar y no tiene riesgos activos
            if (IsEnabled("A04")
                && (p.CulminaAnioVigente is "No" or "Duda")
                && !p.EsMultianualSiguiente
                && activeRisks.Count == 0)
            {
                results.Add(new EvaluatedAlert(
                    "A04", "Crítica", p.ProyectoGestionId, null, null, null, null,
                    $"¿Culmina en {config.AnioFiscal}? {p.CulminaAnioVigente}",
                    "Sin riesgo registrado", null, corte,
                    $"A04:{p.ProyectoGestionId}"));
            }

            // A05, A15, A06, A07: Riesgos activos y acciones
            foreach (var r in activeRisks)
            {
                var score = riskScoringService.Evaluate(r.ProbValor, r.ImpValor, r.Mitigable, config.UmbralRiesgoVigente);

                if (IsEnabled("A05") && score.NivelBaseCodigo == "ALTA" && r.Acciones.Count == 0)
                {
                    results.Add(new EvaluatedAlert(
                        "A05", "Crítica", p.ProyectoGestionId, r.RiesgoId, null, null, null,
                        $"{r.Codigo} · {r.Evento}",
                        "Sin acciones", r.FechaLimite, corte,
                        $"A05:{p.ProyectoGestionId}:R{r.RiesgoId}"));
                }

                if (IsEnabled("A15") && score.EsCritico)
                {
                    results.Add(new EvaluatedAlert(
                        "A15", "Crítica", p.ProyectoGestionId, r.RiesgoId, null, null, null,
                        $"{r.Codigo} · {r.Evento}",
                        "Requiere decisión", null, corte,
                        $"A15:{p.ProyectoGestionId}:R{r.RiesgoId}"));
                }

                foreach (var a in r.Acciones)
                {
                    if (a.EstadoAccion.Equals("Atendida", StringComparison.OrdinalIgnoreCase) || !a.FechaCompromiso.HasValue)
                        continue;

                    var d = projectionService.DiffDays(a.FechaCompromiso.Value, corte);
                    if (d < 0 && IsEnabled("A06"))
                    {
                        var absD = Math.Abs(d);
                        results.Add(new EvaluatedAlert(
                            "A06", "Alta", p.ProyectoGestionId, r.RiesgoId, a.PlanAccionId, null, null,
                            a.Descripcion,
                            $"Vencida hace {absD} {(absD == 1 ? "día" : "días")}",
                            a.FechaCompromiso, corte,
                            $"A06:{p.ProyectoGestionId}:A{a.PlanAccionId}"));
                    }
                    else if (d >= 0 && d <= GetAnticipacion(p.ProyectoGestionId, p.UnidadOrganicaId, isHito: false) && IsEnabled("A07"))
                    {
                        var sit = d == 0 ? "Vence hoy" : $"Vence en {d} {(d == 1 ? "día" : "días")}";
                        results.Add(new EvaluatedAlert(
                            "A07", "Media", p.ProyectoGestionId, r.RiesgoId, a.PlanAccionId, null, null,
                            a.Descripcion, sit, a.FechaCompromiso, corte,
                            $"A07:{p.ProyectoGestionId}:A{a.PlanAccionId}"));
                    }
                }
            }

            // A09: Proyección física no llega a la meta pese a declarar Sí culmina
            var proj = projectionService.ComputeProyeccion(
                p.Pim, p.Devengado, p.DevengadoMensual, p.AvanceFisicoReal, p.RitmoSemanal,
                corte, config.AnioFiscal, config.UmbralLlegaFisicoPct);

            if (IsEnabled("A09") && p.CulminaAnioVigente == "Sí" && proj.FisicoProyectadoFinAnio.HasValue && proj.LlegaAMeta == false)
            {
                results.Add(new EvaluatedAlert(
                    "A09", "Alta", p.ProyectoGestionId, null, null, null, null,
                    $"Respondió «Sí» culmina en {config.AnioFiscal}, pero al ritmo actual cierra el año en {proj.FisicoProyectadoFinAnio.Value:0} %",
                    $"Terminaría el {ProjectProjectionService.FormatShort(proj.FechaTerminoProyectada)}",
                    proj.FechaTerminoProyectada, corte,
                    $"A09:{p.ProyectoGestionId}"));
            }

            // A16 y A17: Notificaciones UPP sin respuesta y riesgos por validar
            foreach (var r in p.Riesgos)
            {
                if (IsEnabled("A16") && r.EstadoCodigo.Equals("PROPUESTO", StringComparison.OrdinalIgnoreCase))
                {
                    var dias = projectionService.DiffDays(corte, r.FechaRegistro);
                    if (dias > config.DiasA16SinRespuestaUpp)
                    {
                        results.Add(new EvaluatedAlert(
                            "A16", "Alta", p.ProyectoGestionId, r.RiesgoId, null, null, null,
                            $"{r.Codigo} · {r.Evento}",
                            $"Hace {dias} días", r.FechaRegistro, corte,
                            $"A16:{p.ProyectoGestionId}:R{r.RiesgoId}"));
                    }
                }

                if (IsEnabled("A17")
                    && riskScoringService.IsActiveRisk(r.EstadoCodigo)
                    && string.Equals(r.EstadoValidacion, "Por validar", StringComparison.OrdinalIgnoreCase))
                {
                    var refDate = r.FechaActualizacion ?? r.FechaRegistro;
                    if (projectionService.DiffDays(corte, refDate) > config.DiasA17PorValidar)
                    {
                        results.Add(new EvaluatedAlert(
                            "A17", "Media", p.ProyectoGestionId, r.RiesgoId, null, null, null,
                            $"{r.Codigo} · {r.Evento}",
                            $"Desde el {ProjectProjectionService.FormatShort(refDate)}",
                            refDate, corte,
                            $"A17:{p.ProyectoGestionId}:R{r.RiesgoId}"));
                    }
                }
            }

            // A08: Sin revisión semanal de riesgos
            if (IsEnabled("A08") && (!p.UltimaRevisionRiesgos.HasValue || projectionService.DiffDays(corte, p.UltimaRevisionRiesgos.Value) > config.DiasA08SinRevision))
            {
                results.Add(new EvaluatedAlert(
                    "A08", "Media", p.ProyectoGestionId, null, null, null, null,
                    $"Última revisión: {ProjectProjectionService.FormatShort(p.UltimaRevisionRiesgos)}",
                    "Revisión pendiente", p.UltimaRevisionRiesgos, corte,
                    $"A08:{p.ProyectoGestionId}"));
            }

            // A18: Discrepancia de avance físico entre SSP y segunda fuente (Decisión D3)
            if (IsEnabled("A18"))
            {
                foreach (var c in p.Contrastes)
                {
                    if (c.SuperaUmbral && c.EstadoConciliacionCodigo.Equals("PENDIENTE", StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new EvaluatedAlert(
                            "A18", "Alta", p.ProyectoGestionId, null, null, null, c.ContrasteFuenteId,
                            $"SSP ({c.ValorPrimario:0.##}%) vs {c.FuenteSecundariaCodigo} ({c.ValorSecundario:0.##}%)",
                            $"Diferencia de {c.DiferenciaAbs:0.##} pp (umbral {c.UmbralAplicado:0.##} pp)",
                            corte, corte,
                            $"A18:{p.ProyectoGestionId}:C{c.ContrasteFuenteId}"));
                    }
                }
            }
        }

        return results
            .OrderBy(a => SeverityOrder.GetValueOrDefault(a.Severidad, 99))
            .ThenBy(a => a.TipoAlertaCodigo, StringComparer.Ordinal)
            .ToList();
    }
}

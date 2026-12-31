using PNSR.SGPI.Domain.Entities.Cfg;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Domain.Services;

public sealed record RiskScoreResult(
    decimal Puntaje,
    string NivelBaseCodigo,
    bool EsCritico,
    string NivelEfectivoCodigo,
    string NivelEfectivoFront,
    long UmbralRiesgoId);

/// <summary>
/// Reglas puras de evaluación y ciclo de vida de riesgos (Decisión D4).
/// Implementa con exactitud matemática la regla de risk.rules.ts del frontend Angular.
/// </summary>
public sealed class RiskScoringService
{
    private const double Tolerance = 1e-9;

    private static readonly HashSet<string> InactiveStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "CERRADO", "PROPUESTO", "RECHAZADO", "Cerrado", "Propuesto", "Rechazado"
    };

    public const decimal DefaultCorteCriticoMaxAlto = 0.280m;

    public RiskScoreResult Evaluate(
        decimal probabilidadValor,
        decimal impactoValor,
        bool mitigable,
        UmbralRiesgo umbralVigente,
        decimal? corteCriticoMaxAlto = null)
    {
        ArgumentNullException.ThrowIfNull(umbralVigente);

        var puntaje = Math.Round(probabilidadValor * impactoValor, 3, MidpointRounding.AwayFromZero);
        var nivelBase = NivelFromScore(puntaje, umbralVigente.CorteBajaMax, umbralVigente.CorteAltaMin);
        var corteCrit = corteCriticoMaxAlto ?? DefaultCorteCriticoMaxAlto;
        var esCriticoPorPuntaje = (double)puntaje > (double)corteCrit + Tolerance;
        var esCritico = esCriticoPorPuntaje || (nivelBase == "ALTA" && !mitigable);
        var nivelEfectivoCodigo = esCritico ? "CRITICO" : nivelBase;
        var nivelEfectivoFront = esCritico ? "CRÍTICO" : nivelBase;

        return new RiskScoreResult(
            puntaje,
            nivelBase,
            esCritico,
            nivelEfectivoCodigo,
            nivelEfectivoFront,
            umbralVigente.UmbralRiesgoId);
    }

    public string NivelFromScore(decimal score, decimal corteBajaMax, decimal corteAltaMin)
    {
        var s = (double)score;
        var cAlta = (double)corteAltaMin;
        var cBaja = (double)corteBajaMax;

        if (s >= cAlta - Tolerance) return "ALTA";
        if (s > cBaja + Tolerance) return "MODERADA";
        return "BAJA";
    }

    public bool IsActiveRisk(string estadoRiesgoCodigo) => !InactiveStates.Contains(estadoRiesgoCodigo);

    public string? EvaluateProjectRiskLevel(
        IEnumerable<(decimal ProbValor, decimal ImpValor, bool Mitigable, string EstadoCodigo)> projectRisks,
        UmbralRiesgo umbralVigente,
        decimal? corteCriticoMaxAlto = null)
    {
        var active = projectRisks.Where(r => IsActiveRisk(r.EstadoCodigo)).ToList();
        if (active.Count == 0) return null;

        var evaluated = active.Select(r => Evaluate(r.ProbValor, r.ImpValor, r.Mitigable, umbralVigente, corteCriticoMaxAlto)).ToList();
        if (evaluated.Any(e => e.EsCritico)) return "CRÍTICO";

        var maxScore = evaluated.Max(e => e.Puntaje);
        return NivelFromScore(maxScore, umbralVigente.CorteBajaMax, umbralVigente.CorteAltaMin);
    }

    /// <summary>
    /// Valida reglas de negocio de creación/edición de riesgo (D4):
    /// - Nivel base ALTA activo exige al menos 1 acción en el plan de respuesta.
    /// - Riesgo nuevo en IDENTIFICADO con >= 1 acción transiciona automáticamente a EN_TRATAMIENTO.
    /// - Registrador con EsValidador = false nace 'Por validar'; con EsValidador = true nace 'Validado'.
    /// </summary>
    public (string EstadoEfectivoCodigo, string? EstadoValidacionInicial) ResolveStateAndValidate(
        string estadoSolicitadoCodigo,
        RiskScoreResult scoreResult,
        int accionesCount,
        bool isNew,
        bool registradorEsValidador,
        bool esNotificacionUpp)
    {
        if (esNotificacionUpp)
            return ("PROPUESTO", null);

        var estadoEfectivo = estadoSolicitadoCodigo;
        if (isNew && estadoEfectivo.Equals("IDENTIFICADO", StringComparison.OrdinalIgnoreCase) && accionesCount >= 1)
        {
            estadoEfectivo = "EN_TRATAMIENTO";
        }

        if (IsActiveRisk(estadoEfectivo) && scoreResult.NivelBaseCodigo == "ALTA" && accionesCount < 1)
        {
            throw new DomainRuleException(
                "RIESGO_ALTA_SIN_PLAN",
                "Todo riesgo activo de nivel base ALTA (o CRÍTICO) debe tener al menos una acción en su plan de respuesta.");
        }

        var estadoValidacion = isNew
            ? (registradorEsValidador ? "Validado" : "Por validar")
            : null;

        return (estadoEfectivo, estadoValidacion);
    }
}

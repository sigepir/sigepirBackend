using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Domain.Services;

public sealed record ReconciliationEvaluation(
    decimal DiferenciaAbs,
    bool SuperaUmbral,
    string EstadoConciliacionCodigo,
    bool DebeEmitirAlertaA18);

/// <summary>
/// Servicio de dominio para contraste de fuentes de avance físico (Decisión D3).
/// Fuente primaria: SSP; fuentes secundarias: PNSR_CAPTURA / INVIERTE_PE.
/// </summary>
public sealed class ProgressReconciliationService
{
    public ReconciliationEvaluation Evaluate(
        decimal valorPrimarioSsp,
        decimal valorSecundario,
        decimal umbralDiscrepanciaPp)
    {
        if (umbralDiscrepanciaPp < 0m)
            throw new DomainRuleException("UMBRAL_INVALIDO", "El umbral de discrepancia no puede ser negativo.");

        var diff = Math.Round(Math.Abs(valorPrimarioSsp - valorSecundario), 4, MidpointRounding.AwayFromZero);
        var supera = diff > umbralDiscrepanciaPp;
        var estado = supera ? "PENDIENTE" : "SIN_DISCREPANCIA";

        return new ReconciliationEvaluation(diff, supera, estado, supera);
    }

    public string ValidateConciliationDecision(string estadoActualCodigo, string decisionCodigo, string? comentario)
    {
        if (!estadoActualCodigo.Equals("PENDIENTE", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainRuleException(
                "CONTRASTE_NO_PENDIENTE",
                $"Solo se pueden conciliar contrastes en estado PENDIENTE (estado actual: {estadoActualCodigo}).");
        }

        var normalized = (decisionCodigo ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized is not ("ACEPTADA" or "CORREGIDA"))
        {
            throw new DomainRuleException(
                "DECISION_CONCILIACION_INVALIDA",
                "La decisión de conciliación debe ser ACEPTADA o CORREGIDA.");
        }

        if (string.IsNullOrWhiteSpace(comentario) || comentario.Trim().Length < 5)
        {
            throw new DomainRuleException(
                "COMENTARIO_CONCILIACION_REQUERIDO",
                "Debe consignar un sustento de al menos 5 caracteres para conciliar la discrepancia.");
        }

        return normalized;
    }
}

namespace PNSR.SGPI.Application.DTOs;

public sealed record NotificacionDto(
    long Id,
    long? AlertaId,
    string Canal,
    string Titulo,
    string Cuerpo,
    DateTimeOffset FechaEnvio,
    bool Leida,
    DateTimeOffset? FechaLectura,
    string? AlertaCodigo,
    string? Severidad,
    string? Cui,
    string? ProyectoCorto);

public sealed record NotificacionesBandejaResponse(
    int Total,
    int NoLeidas,
    IReadOnlyList<NotificacionDto> Items);

public sealed record DespachoAlertasRequest(
    bool SoloCriticas = false,
    bool EnviarInApp = true,
    bool EnviarCorreo = true,
    int MaxAlertasPorCorreo = 25);

public sealed record DespachoAlertasResultadoDto(
    int AlertasEvaluadas,
    int NotificacionesInAppCreadas,
    int CorreosEnviados,
    int CorreosFallidos,
    int DestinatariosProcesados,
    string ModoEnvio,
    DateTimeOffset FechaEjecucion,
    string Detalle);

public sealed record EnviarResumenCorreoRequest(
    string? DestinatarioCorreo = null,
    string? SeveridadMinima = null,
    string? UnidadOrganicaCodigo = null,
    int? MaxAlertas = null);

public sealed record EnviarCorreoPruebaRequest(
    string DestinatarioCorreo,
    string? NombreDestinatario = null,
    string TipoPlantilla = "resumen");

public sealed record CorreoEnvioResultadoDto(
    bool Exitoso,
    string ModoEnvio,
    string Destinatario,
    string Asunto,
    string? RutaPreviewLocal,
    string Mensaje);

/// <summary>
/// Mensaje de correo listo para envío por el adaptador de transporte (SMTP / Preview / Log).
/// </summary>
public sealed record EmailMessage(
    string ToAddress,
    string ToDisplayName,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    IReadOnlyList<string>? CcAddresses = null);

/// <summary>
/// Resultado de entrega del puerto IEmailSender.
/// </summary>
public sealed record EmailSendResult(
    bool Success,
    string Mode,
    string? PreviewFilePath = null,
    string? ErrorMessage = null);

/// <summary>
/// Modelo estructurado para construir correos institucionales de alertas con línea gráfica MVCS/PNSR.
/// </summary>
public sealed record MvcsAlertaCorreoItem(
    string Codigo,
    string Titulo,
    string Severidad,
    string Cui,
    string ProyectoCorto,
    string UnidadOrganica,
    string Texto,
    string Situacion,
    DateOnly? FechaReferencia);

public sealed record MvcsResumenAlertasEmailModel(
    string NombreDestinatario,
    string CargoDestinatario,
    string UnidadOrganicaEtiqueta,
    DateOnly FechaCorte,
    int TotalAlertas,
    int Criticas,
    int Altas,
    int Medias,
    IReadOnlyList<MvcsAlertaCorreoItem> Alertas,
    string FrontendBaseUrl,
    string? LogoUrl = null,
    bool EsCorreoPrueba = false);

public sealed record MvcsAlertaInmediataEmailModel(
    string NombreDestinatario,
    string CargoDestinatario,
    DateOnly FechaCorte,
    MvcsAlertaCorreoItem Alerta,
    string FrontendBaseUrl,
    string? LogoUrl = null,
    bool EsCorreoPrueba = false);

public sealed record MvcsAsignacionProyectoItem(
    string Cui,
    string NombreProyecto,
    string UnidadOrganica,
    string RolAsignado);

public sealed record MvcsAsignacionProyectosEmailModel(
    string NombreDestinatario,
    string CargoDestinatario,
    string AsignadoPor,
    DateOnly FechaAsignacion,
    string? Motivo,
    IReadOnlyList<MvcsAsignacionProyectoItem> Proyectos,
    string FrontendBaseUrl,
    string? LogoUrl = null);

public sealed record MvcsRecuperacionClaveEmailModel(
    string NombreDestinatario,
    string CargoDestinatario,
    string CodigoVerificacion,
    int MinutosVigencia,
    string FrontendBaseUrl,
    string? LogoUrl = null);

using PNSR.SGPI.Application.DTOs;

namespace PNSR.SGPI.Application.Interfaces;

/// <summary>
/// Contexto del usuario autenticado, alcance transversal por unidad orgánica y trazabilidad de la petición.
/// </summary>
public interface ICurrentUserService
{
    long? UsuarioId { get; }
    string? Correo { get; }
    Guid CorrelationId { get; }
    string? IpOrigen { get; }
    string? AgenteNavegador { get; }
    bool IsAuthenticated { get; }
    bool HasGlobalScope { get; }
    IReadOnlyCollection<long> AllowedUnitIds { get; }
    IReadOnlyCollection<string> Permissions { get; }
    IReadOnlyCollection<string> Roles { get; }

    bool HasPermission(string permissionCode);
    bool CanAccessUnit(long unidadOrganicaId);
    bool CanValidateUnit(long unidadOrganicaId);
}

/// <summary>
/// Puerto de identidad corporativa (OIDC / Entra ID / ADFS / Local QA) — P1.
/// </summary>
public interface IIdentityProvider
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<LoginResponse> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task RevokeAsync(long usuarioId, string? motivo = null, CancellationToken ct = default);
    string HashPassword(string plainPassword);
    bool VerifyPassword(string plainPassword, string storedHash);
}

/// <summary>
/// Puerto de integración con APIs institucionales del SSP (Decisión D1).
/// </summary>
public interface ISspClient
{
    Task<IReadOnlyList<SspProjectPayload>> FetchProjectsAsync(DateOnly? updatedSince = null, CancellationToken ct = default);
    Task<SspProjectPayload?> FetchProjectByCuiAsync(string cui, CancellationToken ct = default);
}

public sealed record SspProjectPayload(
    string Cui,
    string NombreOficial,
    string UnidadSspCodigo,
    string EtapaCodigo,
    string ModalidadCodigo,
    string EstadoCodigo,
    string? CodigoUbigeo,
    string? Departamento,
    string? Provincia,
    string? Distrito,
    string? ZonaGeografica,
    int? Beneficiarios,
    int? Conexiones,
    decimal CostoInversion,
    decimal DeficitEstimado,
    decimal? AvanceFisicoReal,
    decimal? AvanceFisicoProg,
    decimal? RitmoSemanal,
    DateOnly? FechaTerminoVigente,
    string? ContratoJson,
    DateOnly FechaCorte,
    IReadOnlyList<SspHitoPayload>? Hitos = null,
    IReadOnlyList<SspCurvaSPayload>? CurvaS = null,
    string? NombreCorto = null,
    double? Latitud = null,
    double? Longitud = null,
    MefPresupuestoPayload? PresupuestoSiaf = null);

public sealed record SspHitoPayload(
    string CodigoHito,
    string TipoHito,
    string Descripcion,
    DateOnly FechaProgramada,
    DateOnly? FechaReal,
    string EstadoHito);

public sealed record SspCurvaSPayload(
    DateOnly FechaPunto,
    decimal ProgramadoPct,
    decimal FisicoPct,
    decimal FinancieroPct);

/// <summary>
/// Puerto de consumo público de Datos Abiertos del MEF (CKAN + respaldo CSV controlado) — Decisión D2.
/// Prohibido scraping contra ofi5.mef.gob.pe/ssi.
/// </summary>
public interface IMefPublicDataClient
{
    Task<IReadOnlyList<MefPresupuestoPayload>> FetchFromCkanAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default);

    Task<IReadOnlyList<MefPresupuestoPayload>> ParseCsvAsync(
        Stream csvStream,
        CancellationToken ct = default);
}

public sealed record MefPresupuestoPayload(
    string Cui,
    short Anio,
    short Mes,
    decimal Pia,
    decimal Pim,
    decimal Certificado,
    decimal Comprometido,
    decimal Devengado,
    decimal Girado,
    string? EstadoSsi,
    DateOnly FechaCorte,
    decimal? CostoActualizadoSsi = null,
    decimal? DevengadoAcumuladoSsi = null);

/// <summary>
/// Puerto de Datos Abiertos INVIERTE.PE (Formato 12-B / Estado Situacional) — Decisión D2/D3.
/// </summary>
public interface IInviertePeClient
{
    Task<IReadOnlyList<InvierteF12BPayload>> FetchFormato12BAsync(IEnumerable<string> cuis, CancellationToken ct = default);
}

public sealed record InvierteF12BPayload(
    string Cui,
    decimal? AvanceFisicoF12B,
    string? EstadoSsi,
    DateOnly FechaCorte);

/// <summary>
/// Puerto oficial de Contrataciones Abiertas OECE / SEACE (paquetes mensuales JSON OCDS 1.1 vía /api/v1/files con verificación SHA)
/// para procesos de selección y contratos de saldos de obra / destrabe.
/// </summary>
public interface ISeaceClient
{
    Task<SeaceOeceSyncResult> FetchLatestOecePackagesAsync(
        IReadOnlySet<string> targetCuis,
        string? lastCompositeSha = null,
        int lookbackMonths = 2,
        CancellationToken ct = default);
}

public sealed record SeaceOeceSyncResult(
    IReadOnlyList<SeaceContratoPayload> Contratos,
    string? CompositeSha,
    int PaquetesConsultados,
    int PaquetesDescargados,
    string Resumen,
    DateOnly? FechaPaquete = null);

public sealed record SeaceContratoPayload(
    string Cui,
    string CodigoContrato,
    string Ejecutor,
    string? RucEjecutor,
    decimal MontoContratado,
    DateOnly? FechaInicio,
    DateOnly? FechaTermino,
    string? Nomenclatura = null,
    string? EstadoProceso = null,
    DateOnly? FechaConvocatoria = null,
    DateOnly? FechaBuenaPro = null,
    string? UrlProceso = null);

/// <summary>
/// Puerto de almacenamiento de evidencias en Drive institucional (Decisión D7).
/// </summary>
public interface IFileStorage
{
    string ProviderName { get; }
    Task<StoredFileResult> UploadAsync(Stream content, string fileName, string mimeType, string folderPath, CancellationToken ct = default);
    Task<Stream?> DownloadAsync(string driveFileId, CancellationToken ct = default);
    Task<FileIntegrityCheckResult> VerifyIntegrityAsync(string driveFileId, string expectedSha256, CancellationToken ct = default);
}

/// <summary>
/// Puerto desacoplado para Curva S oficial (SSP / Invierte.pe F12-B / INFOBRAS -> [Ext].[CacheCurvaSOficiales]).
/// </summary>
public interface ICurvaSOficialClient
{
    string SourceCode { get; }
    Task<IReadOnlyList<SspCurvaSPayload>> FetchCurvaSByCuiAsync(string cui, CancellationToken ct = default);
}

/// <summary>
/// Puerto desacoplado para Valorizaciones oficiales (SSP tipo=8 / INFOBRAS -> [App].[Valorizaciones]).
/// </summary>
public interface IValorizacionesExternasClient
{
    string SourceCode { get; }
    Task<IReadOnlyList<ValorizacionExternaPayload>> FetchValorizacionesByCuiAsync(string cui, CancellationToken ct = default);
}

public sealed record ValorizacionExternaPayload(
    string Cui,
    string NumeroValorizacion,
    string Periodo,
    decimal Monto,
    string Estado,
    DateOnly? FechaPago);

/// <summary>
/// Puerto desacoplado para Obras Paralizadas (SSP / INFOBRAS Ley 31589 -> migración desde Excel VMCS).
/// </summary>
public interface IDestrabeFuenteExterna
{
    string SourceCode { get; }
    Task<IReadOnlyList<DestrabeExternoPayload>> FetchObrasParalizadasAsync(IEnumerable<string> cuis, CancellationToken ct = default);
}

public sealed record DestrabeExternoPayload(
    string Cui,
    string? CodigoInfobras,
    string EstadoObra,
    string? CausalParalizacion,
    DateOnly? FechaParalizacion,
    decimal? AvanceFisicoPct,
    string? EntidadResponsable);

/// <summary>
/// Puerto para lectura de vistas SQL de solo lectura de SIAF en OGEI-MVCS
/// (`vw_SIGEPIR_SIAF_Presupuesto` y `vw_SIGEPIR_SIAF_DevengadoMensual`).
/// </summary>
public interface ISiafOgeiViewClient
{
    bool IsEnabled { get; }
    Task<IReadOnlyList<MefPresupuestoPayload>> FetchPresupuestoAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default);
}

/// <summary>
/// Puerto para lectura de vista SQL de solo lectura de SIGA en OGEI-MVCS
/// (`vw_SIGEPIR_SIGA_ContratosProcesos`: contratos, órdenes y procesos de saldos de obra).
/// </summary>
public interface ISigaOgeiViewClient
{
    bool IsEnabled { get; }
    Task<IReadOnlyList<SigaContratoProcesoPayload>> FetchContratosProcesosAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default);
}

public sealed record SigaContratoProcesoPayload(
    string Cui,
    short AnioEje,
    string TipoDocumento,
    string NumeroDocumento,
    string? NomenclaturaProceso,
    string? Proveedor,
    decimal MontoContratado,
    string Estado,
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    DateOnly FechaCorte,
    string? RucProveedor = null);

/// <summary>
/// Puerto para generación de Lectura Ejecutiva de Proyectos asistida por IA (Gemini / OpenAI)
/// con fallback automático al motor de reglas de SIGEPIR.
/// </summary>
public interface IAiProjectAdvisorClient
{
    bool IsConfigured { get; }
    string ProviderName { get; }
    string ModelName { get; }
    Task<AiGeneratedReading?> GenerateProjectReadingAsync(AiProjectContext context, CancellationToken ct = default);
}

public sealed record AiProjectContext(
    string Cui,
    string Nombre,
    string UnidadOrganica,
    string Etapa,
    string Estado,
    string Ubicacion,
    decimal Pim,
    decimal Devengado,
    decimal? AvanceFisicoReal,
    decimal? AvanceFisicoProg,
    decimal? RitmoSemanal,
    string CulminaAnio,
    bool LlegaMetaAnio,
    decimal? AvanceProyectadoFinAnio,
    decimal DevengadoProyectadoPct,
    IReadOnlyList<string> HitosVencidos,
    IReadOnlyList<string> RiesgosActivos,
    string? EstadoSituacionalSsp,
    string? UltimoSeguimiento,
    DateOnly FechaCorte);

public sealed record AiGeneratedReading(
    string Texto,
    IReadOnlyList<string> Acciones,
    string Motor,
    string Modelo,
    DateTimeOffset GeneradoEn);

/// <summary>
/// Puerto de envío de correos electrónicos institucionales (SMTP / FILE_PREVIEW / LOG_ONLY).
/// </summary>
public interface IEmailSender
{
    string ProviderMode { get; }
    Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}

/// <summary>
/// Generador de plantillas HTML/Texto plano de correos electrónicos con línea gráfica institucional MVCS — PNSR.
/// </summary>
public interface IMvcsEmailTemplateBuilder
{
    (string Subject, string HtmlBody, string PlainTextBody) BuildResumenAlertas(MvcsResumenAlertasEmailModel model);
    (string Subject, string HtmlBody, string PlainTextBody) BuildAlertaInmediata(MvcsAlertaInmediataEmailModel model);
    (string Subject, string HtmlBody, string PlainTextBody) BuildAsignacionProyectos(MvcsAsignacionProyectosEmailModel model);
    (string Subject, string HtmlBody, string PlainTextBody) BuildRecuperacionClave(MvcsRecuperacionClaveEmailModel model);
}

public sealed record StoredFileResult(
    string DriveFileId,
    string DriveRuta,
    string HashSha256,
    long TamanoBytes);

public sealed record FileIntegrityCheckResult(
    string EstadoVerificacion,
    string? ActualSha256);

/// <summary>
/// Caché invalidable de parámetros globales ([Cfg].[Parametros]).
/// </summary>
public interface IParameterCache
{
    Task<string> GetStringAsync(string clave, string defaultValue, CancellationToken ct = default);
    Task<decimal> GetDecimalAsync(string clave, decimal defaultValue, CancellationToken ct = default);
    Task<int> GetIntAsync(string clave, int defaultValue, CancellationToken ct = default);
    Task<DateOnly> GetDateAsync(string clave, DateOnly defaultValue, CancellationToken ct = default);
    void InvalidateAll();
}

/// <summary>
/// Generador de documentos oficiales (PDF, DOCX borrador, XLSX, CSV, TSV) en servidor.
/// </summary>
public interface IDocumentGenerator
{
    byte[] GenerateAyudaMemoriaPdf(AyudaMemoriaDto data);
    byte[] GenerateAyudaMemoriaDocx(AyudaMemoriaDto data);
    byte[] GenerateAyudaMemoriaTxt(AyudaMemoriaDto data);
    byte[] GenerateTabularXlsx(string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
    byte[] GenerateDelimited(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows, char delimiter);
}

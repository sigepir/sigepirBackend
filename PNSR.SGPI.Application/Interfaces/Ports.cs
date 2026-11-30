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
    DateOnly FechaCorte);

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
/// Puerto de Contrataciones Abiertas OECE / SEACE (OCDS) para contraste contractual.
/// </summary>
public interface ISeaceClient
{
    Task<IReadOnlyList<SeaceContratoPayload>> FetchContractsByCuiAsync(string cui, CancellationToken ct = default);
}

public sealed record SeaceContratoPayload(
    string Cui,
    string CodigoContrato,
    string Ejecutor,
    string? RucEjecutor,
    decimal MontoContratado,
    DateOnly? FechaInicio,
    DateOnly? FechaTermino);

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

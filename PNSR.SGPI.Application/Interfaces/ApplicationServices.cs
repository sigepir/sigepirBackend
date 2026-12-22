using System.Text.Json.Nodes;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.DTOs.Ssp;

namespace PNSR.SGPI.Application.Interfaces;

public interface IAuthService
{
    CaptchaResponse GenerarCaptcha();
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
    Task<RecuperacionClaveResponse> SolicitarRecuperacionClaveAsync(SolicitarRecuperacionClaveRequest request, CancellationToken ct = default);
    Task<RecuperacionClaveResponse> RestablecerClaveAsync(RestablecerClaveRequest request, CancellationToken ct = default);
    Task<MeResponse> GetMeAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MenuItemDto>> GetMyMenusAsync(CancellationToken ct = default);
    Task UpdatePreferenciaNavAsync(PreferenciaNavRequest request, CancellationToken ct = default);
}

public interface ICatalogoQueryService
{
    Task<CatalogosLoteDto> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CatalogoItemDto>> GetByCodeAsync(string codigo, CancellationToken ct = default);
    Task<IReadOnlyList<UnidadOrganicaDto>> GetUnidadesOrganicasAsync(CancellationToken ct = default);
    Task<EscalasRiesgoDto> GetEscalasRiesgoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TipoAlertaDto>> GetTiposAlertaAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UbigeoDto>> GetUbigeoCascadeAsync(string? dep, string? prov, CancellationToken ct = default);
}

public interface IParametroService
{
    Task<ParametrosConfigDto> GetConfigAsync(CancellationToken ct = default);
    Task<ParametrosConfigDto> UpdateConfigAsync(UpdateParametrosRequest request, CancellationToken ct = default);
    Task<EscalasRiesgoDto> RestablecerOeceAsync(CancellationToken ct = default);
    Task<CalendarioCortesDto> GetCalendarioCortesAsync(CancellationToken ct = default);
    Task<CalendarioCortesDto> UpdateCalendarioCortesAsync(UpdateCalendarioCortesRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<CorteCerradoDto>> GetCortesCerradosAsync(CancellationToken ct = default);
    Task<CorteCerradoDto> CerrarCorteAsync(CerrarCorteRequest request, CancellationToken ct = default);
    Task ReabrirCorteAsync(string tipoCorte, string periodoClave, CancellationToken ct = default);
}

public interface IProyectoService
{
    Task<DashboardResumenDto> GetDashboardResumenAsync(string? uo, string? pri, string? tipoCartera, CancellationToken ct = default);
    Task<BusquedaGlobalResponse> SearchGlobalAsync(string query, CancellationToken ct = default);
    Task<PagedResult<ProyectoResumenDto>> GetProyectosAsync(ProyectoFilterQuery filter, CancellationToken ct = default);
    Task<ProyectoFicha360Dto> GetFicha360Async(string cui, CancellationToken ct = default);
    Task<LecturaIaProyectoDto> GetLecturaIaAsync(string cui, bool refresh = false, CancellationToken ct = default);
    Task<HitoDto> CrearHitoAsync(string cui, CrearHitoRequest request, CancellationToken ct = default);
    Task<HitoDto?> ValidarHitoAsync(string cui, long hitoId, ValidarHitoRequest request, CancellationToken ct = default);
    Task<HitoDto> ReprogramarHitoAsync(string cui, long hitoId, ReprogramarHitoRequest request, int? ifMatchVersion, CancellationToken ct = default);
    Task<ContrasteFuenteDto> ConciliarContrasteAsync(string cui, long contrasteId, ConciliarContrasteRequest request, CancellationToken ct = default);
}

public interface ISeguimientoService
{
    Task<SeguimientoBandejaResponse> GetBandejaAsync(CancellationToken ct = default);
    Task<SeguimientoBandejaItemDto> RegistrarSeguimientoAsync(string cui, SeguimientoSemanalRequest request, CancellationToken ct = default);
    Task ConfirmarRevisionRiesgosAsync(string cui, CancellationToken ct = default);
    Task<IReadOnlyList<ProyeccionMensualDto>> GetProyeccionesMensualesAsync(string cui, CancellationToken ct = default);
    Task<ProyeccionMensualDto> RegistrarProyeccionMensualAsync(string cui, ProyeccionMensualRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<CartaFianzaDto>> GetCartasFianzaAsync(string cui, CancellationToken ct = default);
    Task<IReadOnlyList<CartaFianzaDto>> UpdateCartasFianzaAsync(string cui, IReadOnlyDictionary<string, DateOnly> updates, CancellationToken ct = default);
    Task<IReadOnlyList<ValorizacionDto>> GetValorizacionesAsync(string cui, CancellationToken ct = default);
}

public interface IRiesgoService
{
    Task<IReadOnlyList<RiesgoResumenDto>> GetRiesgosAsync(string? uo, string? q, string? niv, string? est, string? p, string? i, string? cat, CancellationToken ct = default);
    Task<RiesgoDetalleDto> GetByIdAsync(long id, CancellationToken ct = default);
    Task<RiesgoDetalleDto> CreateAsync(RiesgoUpsertRequest request, CancellationToken ct = default);
    Task<RiesgoDetalleDto> UpdateAsync(long id, RiesgoUpsertRequest request, int? ifMatchVersion, CancellationToken ct = default);
    Task<RiesgoDetalleDto> AceptarAsync(long id, CancellationToken ct = default);
    Task<RiesgoDetalleDto> RechazarAsync(long id, RechazarRiesgoRequest request, CancellationToken ct = default);
    Task<RiesgoDetalleDto> ValidarAsync(long id, CancellationToken ct = default);
    Task<RiesgoDetalleDto> ObservarAsync(long id, ObservarRiesgoRequest request, CancellationToken ct = default);
}

public interface ICompromisoService
{
    Task<CompromisosBandejaResponse> GetCompromisosAsync(CancellationToken ct = default);
    Task<CompromisoDto> CreateAsync(CompromisoUpsertRequest request, CancellationToken ct = default);
    Task<CompromisoDto> UpdateAsync(long id, CompromisoUpsertRequest request, int? ifMatchVersion, CancellationToken ct = default);
}

public interface IPriorizadoService
{
    Task<PriorizadosEstadoResponse> GetEstadoAsync(CancellationToken ct = default);
    Task<PriorizadosEstadoResponse> AplicarCambioAsync(PriorizadoUpsertRequest request, CancellationToken ct = default);
}

public interface IAlertaService
{
    Task<AlertasResumenResponse> GetAlertasAsync(string? severidad, CancellationToken ct = default);
    Task<int> RecalcularAlertasAsync(CancellationToken ct = default);
}

public interface INotificacionService
{
    Task<NotificacionesBandejaResponse> GetMisNotificacionesAsync(bool soloNoLeidas = false, string? canal = null, int limit = 50, CancellationToken ct = default);
    Task MarcarLeidaAsync(long notificacionId, CancellationToken ct = default);
    Task<int> MarcarTodasLeidasAsync(CancellationToken ct = default);
    Task<DespachoAlertasResultadoDto> DespacharNotificacionesAlertasAsync(DespachoAlertasRequest? request = null, CancellationToken ct = default);
    Task<CorreoEnvioResultadoDto> EnviarResumenCorreoAsync(EnviarResumenCorreoRequest request, CancellationToken ct = default);
    Task<CorreoEnvioResultadoDto> EnviarCorreoPruebaAsync(EnviarCorreoPruebaRequest request, CancellationToken ct = default);
    Task<string> PrevisualizarPlantillaHtmlAsync(string tipo = "resumen", string? severidadMinima = null, CancellationToken ct = default);
}

public interface IReporteService
{
    Task<AyudaMemoriaDto> GetAyudaMemoriaJsonAsync(string cui, string tipo, CancellationToken ct = default);
    Task<GeneratedFileResult> ExportAyudaMemoriaAsync(string cui, string tipo, string formato, CancellationToken ct = default);
    Task<GeneratedFileResult> ExportReporteTabularAsync(string tipo, string formato, CancellationToken ct = default);
    Task<VerificacionDocumentoDto?> VerificarCodigoAsync(string codigo, CancellationToken ct = default);
    Task<PagedResult<ExportacionBitacoraDto>> GetBitacoraAsync(int page, int pageSize, CancellationToken ct = default);
}

public interface IArchivoService
{
    Task<ArchivoMetadataDto> UploadAsync(Stream content, string fileName, string mimeType, string entidadTipo, long entidadId, string tipoEvidenciaCodigo, CancellationToken ct = default);
    Task<(Stream Content, string MimeType, string FileName)?> DownloadAsync(long archivoId, CancellationToken ct = default);
    Task<int> VerifyPendingFilesAsync(CancellationToken ct = default);
}

public interface ISincronizacionService
{
    Task<IReadOnlyList<LoteCargaDto>> GetLotesAsync(CancellationToken ct = default);
    Task<LoteCargaDto> EjecutarSyncAsync(string fuenteCodigo, Stream? csvStream = null, CancellationToken ct = default, string? fileName = null);
    Task EnsureSspPortfolioSyncedAsync(CancellationToken ct = default);
}

public interface IAdminAuditoriaService
{
    Task<PagedResult<EventoAuditoriaDto>> GetEventosAuditoriaAsync(string? entidad, long? usuarioId, DateTimeOffset? desde, DateTimeOffset? hasta, Guid? correlacionId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<UsuarioAdminDto>> GetUsuariosAsync(CancellationToken ct = default);
    Task<UsuarioAdminDto> UpsertUsuarioAsync(UsuarioAdminUpsertRequest request, CancellationToken ct = default);
    Task<UsuarioAdminDto> SetUsuarioActivoAsync(long id, bool activo, CancellationToken ct = default);
    Task<IReadOnlyList<RolAdminDto>> GetRolesAsync(CancellationToken ct = default);
    Task<RolAdminDto> UpsertRolAsync(RolAdminUpsertRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PermisoAdminDto>> GetPermisosAsync(CancellationToken ct = default);
    Task LogAccesoDenegadoAsync(string ruta, string metodo, string? permisoFaltante, CancellationToken ct = default);
}

/// <summary>
/// Filtros y opciones de rendimiento opcionales para GET /api/v1/pnsr/monitoreo.
/// Todos los campos son opcionales; si no se envían, el endpoint devuelve toda la cartera nacional.
/// </summary>
public sealed record PnsrMonitoreoFilter(
    string? Ubigeo = null,
    string? Departamento = null,
    string? Provincia = null,
    string? Distrito = null,
    string? NivelRiesgo = null,
    string? TipoCompromiso = null,
    bool? SoloPriorizados = null,
    bool? SoloConRiesgos = null,
    bool? SoloConCompromisosPendientes = null,
    bool? SoloParalizadas = null,
    bool? IncluirDetalle = null,
    bool? SoloActivos = null,
    bool BypassCache = false);

/// <summary>
/// Respuesta pre-serializada UTF-8 de GET /api/v1/pnsr/monitoreo con ETag y metadatos de diagnóstico.
/// </summary>
public sealed record PnsrMonitoreoRawResult(
    byte[] JsonBytes,
    string ETag,
    string DataSource,
    DateTimeOffset SspUpdatedAtUtc,
    int TotalCount,
    long ElapsedMs);

/// <summary>
/// Invalidación inmediata en memoria cuando cambian riesgos, priorizados, compromisos o alertas locales.
/// </summary>
public interface IPnsrMonitoreoCacheInvalidator
{
    long LocalEnrichmentVersion { get; }
    void InvalidateLocalEnrichment();
}

/// <summary>
/// Servicio de monitoreo nacional (SSP-MVCS) enriquecido con riesgos 5x5, priorización,
/// compromisos y obras paralizadas (en desarrollo) para el mapa del Perú.
/// </summary>
public interface IPnsrMonitoreoService
{
    Task<SspApiResponse<IReadOnlyList<JsonObject>>> GetMonitoreoSspEnriquecidoAsync(
        int tipo = 1,
        int? idProyecto = null,
        PnsrMonitoreoFilter? filter = null,
        CancellationToken ct = default);

    Task<PnsrMonitoreoRawResult> GetMonitoreoSspEnriquecidoRawAsync(
        int tipo = 1,
        int? idProyecto = null,
        PnsrMonitoreoFilter? filter = null,
        CancellationToken ct = default);

    Task WarmupCarteraNacionalAsync(CancellationToken ct = default);

    Task RefreshCarteraNacionalAsync(int tipo = 1, CancellationToken ct = default);
}

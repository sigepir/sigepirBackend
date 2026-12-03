using System.Text.Json;
using System.Text.Json.Serialization;

namespace PNSR.SGPI.Application.DTOs.Ssp;

/// <summary>
/// Secciones oficiales (tipo 1 al 10) del endpoint GET /api/v1/pnsr/monitoreo del SSP-MVCS.
/// </summary>
public enum SspSeccionTipo
{
    DatosGeneralesUbicacion = 1,
    FinanciamientoMefPia = 2,
    ContratosObraSupervision = 3,
    AvancesPlazosSeguimiento = 4,
    LiquidacionRecepcion = 5,
    Adelantos = 6,
    CartasFianza = 7,
    Valorizaciones = 8,
    AmpliacionesPresupuestos = 9,
    MetasSaneamiento = 10
}

/// <summary>
/// Envelope estándar de todas las respuestas de la API del SSP-MVCS.
/// </summary>
public sealed record SspApiResponse<T>(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("data")] T? Data,
    [property: JsonPropertyName("errors")] IReadOnlyList<string>? Errors
);

/// <summary>
/// Solicitud de autenticación para POST /api/v1/auth/login del SSP-MVCS.
/// </summary>
public sealed record SspLoginRequestDto(
    [property: JsonPropertyName("usuario")] string Usuario,
    [property: JsonPropertyName("clave")] string Clave
);

/// <summary>
/// Datos del token JWT retornado por POST /api/v1/auth/login del SSP-MVCS.
/// </summary>
public sealed record SspLoginResponseDto(
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("expiresAt")] DateTimeOffset ExpiresAt,
    [property: JsonPropertyName("usuarioId")] int UsuarioId,
    [property: JsonPropertyName("nombre")] string? Nombre,
    [property: JsonPropertyName("cargo")] string? Cargo,
    [property: JsonPropertyName("flagJunin")] bool FlagJunin
);

/// <summary>
/// Sección tipo = 1: Datos generales y ubicación geográfica del proyecto en el SSP.
/// Nota: <see cref="Ubigeo"/> puede contener espacios o múltiples códigos separados por coma.
/// </summary>
public sealed record SspProyectoDatosGeneralesDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("subsector")] string? Subsector,
    [property: JsonPropertyName("subprograma")] string? Subprograma,
    [property: JsonPropertyName("anio")] int? Anio,
    [property: JsonPropertyName("codSnip")] int? CodSnip,
    [property: JsonPropertyName("codigoUnificado")] int? CodigoUnificado,
    [property: JsonPropertyName("nomProyecto")] string? NomProyecto,
    [property: JsonPropertyName("unidadEjecutora")] string? UnidadEjecutora,
    [property: JsonPropertyName("ubigeo")] string? Ubigeo,
    [property: JsonPropertyName("depa")] string? Depa,
    [property: JsonPropertyName("prov")] string? Prov,
    [property: JsonPropertyName("dist")] string? Dist,
    [property: JsonPropertyName("ccpp")] string? Ccpp,
    [property: JsonPropertyName("vTipoUbicacion")] string? VTipoUbicacion,
    [property: JsonPropertyName("dCoordenada1")] decimal? DCoordenada1,
    [property: JsonPropertyName("dCoordenada2")] decimal? DCoordenada2,
    [property: JsonPropertyName("vCuadrante")] string? VCuadrante,
    [property: JsonPropertyName("poblacionSnip")] int? PoblacionSnip,
    [property: JsonPropertyName("modalidadFinanciamiento")] string? ModalidadFinanciamiento,
    [property: JsonPropertyName("tipoProyecto")] string? TipoProyecto,
    [property: JsonPropertyName("tipoInversion")] string? TipoInversion,
    [property: JsonPropertyName("ambito")] string? Ambito,
    [property: JsonPropertyName("flagEmergencia")] bool? FlagEmergencia,
    [property: JsonPropertyName("flagReconstruccion")] bool? FlagReconstruccion,
    [property: JsonPropertyName("flagServicio")] bool? FlagServicio
);

/// <summary>
/// Sección tipo = 2: Financiamiento, MEF, PIA, convenios y transferencias.
/// </summary>
public sealed record SspProyectoFinanciamientoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("costoActual")] decimal? CostoActual,
    [property: JsonPropertyName("montoConvenio")] decimal? MontoConvenio,
    [property: JsonPropertyName("montoPorPIA")] decimal? MontoPorPia,
    [property: JsonPropertyName("pimAnioActual")] decimal? PimAnioActual,
    [property: JsonPropertyName("devengadoAnioActual")] decimal? DevengadoAnioActual,
    [property: JsonPropertyName("devengadoAcumulado")] decimal? DevengadoAcumulado,
    [property: JsonPropertyName("pmiAnio1")] decimal? PmiAnio1,
    [property: JsonPropertyName("pmiAnio2")] decimal? PmiAnio2,
    [property: JsonPropertyName("pmiAnio3")] decimal? PmiAnio3,
    [property: JsonPropertyName("estadoPIP")] string? EstadoPip,
    [property: JsonPropertyName("transferenciaOEEE")] decimal? TransferenciaOeee,
    [property: JsonPropertyName("montoTransferirNE")] decimal? MontoTransferirNe,
    [property: JsonPropertyName("nroSegunDecretos")] string? NroSegunDecretos,
    [property: JsonPropertyName("fechaSegunDecretos")] string? FechaSegunDecretos,
    [property: JsonPropertyName("nroConvenio")] string? NroConvenio
);

/// <summary>
/// Sección tipo = 3: Contratos de obra y supervisión.
/// Respeta exactamente el nombre JSON "tipoEjecuccion" expuesto por la API SSP.
/// </summary>
public sealed record SspProyectoContratoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("tipoEjecuccion")] string? TipoEjecuccion,
    [property: JsonPropertyName("montoReferencial")] decimal? MontoReferencial,
    [property: JsonPropertyName("fechaConvocatoria")] DateTime? FechaConvocatoria,
    [property: JsonPropertyName("buenaPro")] DateTime? BuenaPro,
    [property: JsonPropertyName("buenaProConsentida")] DateTime? BuenaProConsentida,
    [property: JsonPropertyName("tipoEmpresa")] string? TipoEmpresa,
    [property: JsonPropertyName("empresa")] string? Empresa,
    [property: JsonPropertyName("integrantes")] string? Integrantes,
    [property: JsonPropertyName("nroContrato")] string? NroContrato,
    [property: JsonPropertyName("montoContratado")] decimal? MontoContratado,
    [property: JsonPropertyName("fechaFirmaContrato")] DateTime? FechaFirmaContrato,
    [property: JsonPropertyName("convenioNE")] string? ConvenioNe,
    [property: JsonPropertyName("fechaConvenio")] DateTime? FechaConvenio,
    [property: JsonPropertyName("montoReferencialSupervisor")] decimal? MontoReferencialSupervisor,
    [property: JsonPropertyName("fechaConvocatoriaSupervisor")] DateTime? FechaConvocatoriaSupervisor,
    [property: JsonPropertyName("buenaProSupervisor")] DateTime? BuenaProSupervisor,
    [property: JsonPropertyName("buenaProConsentidaSupervisor")] DateTime? BuenaProConsentidaSupervisor,
    [property: JsonPropertyName("tipoEmpresaSupervisor")] string? TipoEmpresaSupervisor,
    [property: JsonPropertyName("empresaSupervisor")] string? EmpresaSupervisor,
    [property: JsonPropertyName("integrantesSupervisor")] string? IntegrantesSupervisor,
    [property: JsonPropertyName("nroContratoSupervisor")] string? NroContratoSupervisor,
    [property: JsonPropertyName("montoContratadoSupervisor")] decimal? MontoContratadoSupervisor,
    [property: JsonPropertyName("fechaFirmaContratoSupervisor")] DateTime? FechaFirmaContratoSupervisor
);

/// <summary>
/// Sección tipo = 4: Avances, estado de ejecución, plazos y seguimiento.
/// Nota: aunque el contrato expone fechaParalizacion/fechaFinAmplParalizacion,
/// no se aplica lógica de negocio sobre paralizados mientras dicho módulo está en modificación.
/// </summary>
public sealed record SspProyectoAvanceSeguimientoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("fechaEntregaTerreno")] DateTime? FechaEntregaTerreno,
    [property: JsonPropertyName("residenteObra")] string? ResidenteObra,
    [property: JsonPropertyName("supervisorDesignado")] string? SupervisorDesignado,
    [property: JsonPropertyName("fechaInicioEstimado")] DateTime? FechaInicioEstimado,
    [property: JsonPropertyName("fechaInicio")] DateTime? FechaInicio,
    [property: JsonPropertyName("plazoEjecucion")] int? PlazoEjecucion,
    [property: JsonPropertyName("fechaFinContractualFormula")] DateTime? FechaFinContractualFormula,
    [property: JsonPropertyName("avanceFisicoEjecutado")] decimal? AvanceFisicoEjecutado,
    [property: JsonPropertyName("avanceFisicoProgramado")] decimal? AvanceFisicoProgramado,
    [property: JsonPropertyName("avanceFinancieroReal")] decimal? AvanceFinancieroReal,
    [property: JsonPropertyName("estadoEjecucion")] string? EstadoEjecucion,
    [property: JsonPropertyName("estado")] string? Estado,
    [property: JsonPropertyName("subEstado")] string? SubEstado,
    [property: JsonPropertyName("subEstado2")] string? SubEstado2,
    [property: JsonPropertyName("fechaFinAmplParalizacion")] DateTime? FechaFinAmplParalizacion,
    [property: JsonPropertyName("fechaFinReal")] DateTime? FechaFinReal,
    [property: JsonPropertyName("fechaRecepcion")] DateTime? FechaRecepcion,
    [property: JsonPropertyName("fechaFinProbable")] DateTime? FechaFinProbable,
    [property: JsonPropertyName("totalAmpliacionDias")] int? TotalAmpliacionDias,
    [property: JsonPropertyName("estadoSituacional")] string? EstadoSituacional,
    [property: JsonPropertyName("acciones")] string? Acciones,
    [property: JsonPropertyName("fechaParalizacion")] DateTime? FechaParalizacion,
    [property: JsonPropertyName("fechaUltimoCambioEstado")] DateTime? FechaUltimoCambioEstado,
    [property: JsonPropertyName("monitores")] string? Monitores
);

/// <summary>
/// Sección tipo = 5: Liquidación y recepción de obra/supervisión.
/// </summary>
public sealed record SspProyectoLiquidacionDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("resolucion")] string? Resolucion,
    [property: JsonPropertyName("fechaAprobacionLiquidacion")] DateTime? FechaAprobacionLiquidacion,
    [property: JsonPropertyName("montoLiquidacion")] decimal? MontoLiquidacion,
    [property: JsonPropertyName("resolucionSupervision")] string? ResolucionSupervision,
    [property: JsonPropertyName("fechaAprobacionLiqSupervision")] DateTime? FechaAprobacionLiqSupervision,
    [property: JsonPropertyName("montoLiqSupervision")] decimal? MontoLiqSupervision,
    [property: JsonPropertyName("tipoReceptora")] string? TipoReceptora,
    [property: JsonPropertyName("unidadReceptora")] string? UnidadReceptora,
    [property: JsonPropertyName("fechaFinalEntregaObraOperacion")] DateTime? FechaFinalEntregaObraOperacion,
    [property: JsonPropertyName("fechaFormatoSNIP14")] DateTime? FechaFormatoSnip14,
    [property: JsonPropertyName("iTipoFormatoCierre")] int? ITipoFormatoCierre,
    [property: JsonPropertyName("formato")] string? Formato
);

/// <summary>
/// Sección tipo = 6: Adelantos (cardinalidad 1 a N por idProyecto).
/// </summary>
public sealed record SspProyectoAdelantoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("fechaAdelanto")] DateTime? FechaAdelanto,
    [property: JsonPropertyName("tipoAdelanto")] string? TipoAdelanto,
    [property: JsonPropertyName("nroAdelanto")] string? NroAdelanto,
    [property: JsonPropertyName("monto")] decimal? Monto
);

/// <summary>
/// Sección tipo = 7: Cartas fianza (cardinalidad 1 a N por idProyecto).
/// Nota: <see cref="DiasRestante"/> puede ser negativo cuando la carta fianza está vencida.
/// </summary>
public sealed record SspProyectoCartaFianzaDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("entidadFinanciera")] string? EntidadFinanciera,
    [property: JsonPropertyName("nroCF")] string? NroCf,
    [property: JsonPropertyName("tipoCF")] string? TipoCf,
    [property: JsonPropertyName("fechaInicio")] DateTime? FechaInicio,
    [property: JsonPropertyName("fechaFin")] DateTime? FechaFin,
    [property: JsonPropertyName("monto")] decimal? Monto,
    [property: JsonPropertyName("porcentaje")] decimal? Porcentaje,
    [property: JsonPropertyName("flagVerificado")] bool? FlagVerificado,
    [property: JsonPropertyName("tipoAccion")] string? TipoAccion,
    [property: JsonPropertyName("diasRestante")] int? DiasRestante,
    [property: JsonPropertyName("fechaRenovacion")] DateTime? FechaRenovacion
);

/// <summary>
/// Sección tipo = 8: Valorizaciones (cardinalidad 1 a N por idProyecto; suele devolver arreglo vacío []).
/// DTO base extensible y tolerante: cualquier propiedad adicional que retorne el SSP se preserva en <see cref="DatosAdicionales"/>.
/// </summary>
public sealed class SspProyectoValorizacionDto
{
    [JsonPropertyName("idProyecto")]
    public int? IdProyecto { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? DatosAdicionales { get; init; }
}

/// <summary>
/// Sección tipo = 9: Ampliaciones de plazo, suspensiones y adicionales/deductivos presupuestales.
/// EXCLUSIÓN TEMPORAL: No se implementa lógica ni reglas de proyectos paralizados
/// porque el módulo de paralizaciones del SSP se encuentra actualmente en modificación.
/// </summary>
public sealed record SspProyectoAmpliacionPresupuestoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("numeroSuspensiones")] int? NumeroSuspensiones,
    [property: JsonPropertyName("numeroAmpliaciones")] int? NumeroAmpliaciones,
    [property: JsonPropertyName("diasPlazoAmpliado")] int? DiasPlazoAmpliado,
    [property: JsonPropertyName("numeroPresupuestosAdicionales")] int? NumeroPresupuestosAdicionales,
    [property: JsonPropertyName("montoPresupuestoAmpliado")] decimal? MontoPresupuestoAmpliado,
    [property: JsonPropertyName("numeroPresupuestosDeductivos")] int? NumeroPresupuestosDeductivos,
    [property: JsonPropertyName("montoPresupuestoDeductivo")] decimal? MontoPresupuestoDeductivo
);

/// <summary>
/// Sección tipo = 10: Metas de saneamiento (conexiones de agua, UBS/alcantarillado, PTAP y PTACH).
/// Respeta exactamente el nombre JSON "rehabilitadaUBSyAlcantarillado" expuesto por la API SSP.
/// </summary>
public sealed record SspProyectoMetaSaneamientoDto(
    [property: JsonPropertyName("idProyecto")] int IdProyecto,
    [property: JsonPropertyName("nuevasConexionesDomiciliariasAgua")] decimal? NuevasConexionesDomiciliariasAgua,
    [property: JsonPropertyName("rehabilitadasConexionesDomiciliariasAgua")] decimal? RehabilitadasConexionesDomiciliariasAgua,
    [property: JsonPropertyName("nuevasUBSyAlcantarillado")] decimal? NuevasUbsYAlcantarillado,
    [property: JsonPropertyName("rehabilitadaUBSyAlcantarillado")] decimal? RehabilitadaUbsYAlcantarillado,
    [property: JsonPropertyName("nuevasPTAPAlcantarillado")] decimal? NuevasPtapAlcantarillado,
    [property: JsonPropertyName("rehabilitadasPTAPAlcantarillado")] decimal? RehabilitadasPtapAlcantarillado,
    [property: JsonPropertyName("nuevasPTACH")] decimal? NuevasPtach,
    [property: JsonPropertyName("rehabilitadasPTACH")] decimal? RehabilitadasPtach
);

/// <summary>
/// Resultado consolidado de una ejecución de sincronización paginada para una sección del SSP.
/// </summary>
public sealed record SspSincronizacionSeccionResultDto(
    SspSeccionTipo Tipo,
    int PaginasConsultadas,
    int TotalFilasObtenidas,
    int TotalProyectosDistintos,
    bool EsSeccionUnoAMuchos,
    DateTimeOffset EjecutadoEn,
    string Observacion
);

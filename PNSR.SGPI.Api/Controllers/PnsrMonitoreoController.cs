using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Services;

namespace PNSR.SGPI.Api.Controllers;

/// <summary>
/// API espejo de SSP-MVCS enriquecida por SIGEPIR para el Visor Geográfico Nacional (Mapa del Perú).
/// Devuelve TODOS los proyectos activos del país sin paginación manteniendo la misma estructura JSON del SSP
/// (`{ success, message, data, errors }`), añadiendo por proyecto los nodos de riesgo, priorizado,
/// compromisos y obrasParalizadas (fichas de destrabe + estado SSP). Acceso público temporal sin JWT.
/// </summary>
[ApiController]
[Route("api/v1/pnsr")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class PnsrMonitoreoController(
    IPnsrMonitoreoService monitoreoService,
    IOptions<SspOptions> sspOptions,
    TimeProvider timeProvider) : ControllerBase
{
    /// <summary>
    /// Obtiene TODOS los proyectos del país (sin paginación) en el formato original del SSP-MVCS, enriquecidos con Riesgos, Priorizados, Compromisos y Obras Paralizadas.
    /// </summary>
    /// <remarks>
    /// ### Contrato de compatibilidad con el Mapa Nacional (sin paginación)
    /// - **Sin paginación:** cuando no se envía `idProyecto`, retorna **la cartera completa de todo el país** en un solo arreglo `data[]` para pintarlos directamente en el mapa del Perú.
    /// - Conserva intacto el envelope `{ success, message, data, errors }` y **todos los campos originales del SSP** (`idProyecto`, `codigoUnificado`, `nomProyecto`, `anio`, `depa`, `prov`, `dist`, `dCoordenada1`, `dCoordenada2`, etc.).
    ///   - **Significado del campo `anio`:** corresponde al **año de registro / creación original del proyecto en el SSP-MVCS** (p. ej. `2013`, `2021`, `2024`), y no al año fiscal vigente. El Visor debe etiquetarlo acorde (p. ej. *«Año de registro SSP»* o *«Año de inicio»*).
    /// - Añade campos/nodos adicionales en cada objeto de `data[]` cruzados por `codigoUnificado` (CUI):
    ///   1. `estadoProyecto` (estado actual del proyecto), `unidadPnsr` / `unidadPnsrNombre` (unidad del PNSR a cargo) y `montoInversion` (costo de inversión en soles).
    ///   2. `ubigeoDistrito` (`"200304"`) y `ubigeoProyecto` (`{ departamento, provincia, distrito, ccpp, ccppLista, fuente }`): UBIGEO oficial INEI normalizado a 2/4/6/10 dígitos (sin espacios) manteniendo intacto el campo original `ubigeo` de SSP.
    ///   3. `riesgo`: semáforo 5x5 (`nivelRiesgo` — `"CRÍTICO"`, `"ALTA"`, `"MODERADA"`, `"BAJA"` o `"SIN RIESGOS REGISTRADOS"`, `severidadSemaforo`, `colorHex`, `puntajeMaximo`, contadores por nivel, `alertasCriticas` e `items[]`).
    ///   4. `priorizado`: proyectos priorizados (`esPriorizado`, `meta`, `fechaMeta`, `sustento`, `fechaDesde`). Independiente de compromisos/contingencia.
    ///   5. `compromisos`: compromisos de la bandeja con su tipo (`esCompromiso`, `esContingencia`, `tipo`: `Compromiso` | `Contingencia`, `total`, `totalCompromiso`, `totalContingencia`, `pendientes`, `enCurso`, `cumplidos`, `vencidos` e `items[]`).
    ///   6. `obrasParalizadas`: estado real de obras paralizadas y fichas de destrabe (`enDesarrollo: false`, `estadoModulo: "ACTIVO"`, `esParalizada`, `tieneFichaDestrabe`, `estadoObra`, `subEstado`, `motivo`, `hitoActual`, `fechaParalizacion`, `fechaEstimadaDestrabe`, `responsable`, `presupuestoNecesario2027`, `apm2027`, `fechaActualizacion` y `detalle` cuando `incluirDetalle=true`).
    ///   7. `actualizacion`: fecha y hora real de la última actualización del proyecto (en hora oficial de Perú `UTC-5`, nunca generada por reloj) y su fuente real (`fechaHora`, `fechaHoraUtc`, `fechaFormateada`, `fuente`: `"SSP"` | `"Obras paralizadas"` | `"SIGEPIR"`, `fuenteCodigo`, `modulo`, `texto` listo para mostrar —p. ej. `"Actualizado al 30/12/2026, 13:20 – Fuente: SSP"`— y `porFuente` con la última marca por separado de `ssp`, `obrasParalizadas` y `sigepir`).
    ///
    /// ### Rendimiento y frescura de datos
    /// - **Caché L1 pre-serializada (`byte[]` UTF-8) + `ETag`/`304 Not Modified`:** responde desde RAM en **&lt; 20 ms** comprimido con Brotli/Gzip. Si el cliente envía `If-None-Match` y no hubo cambios, responde `304 Not Modified` (0 bytes).
    /// - **Caché L2 persistente en SQL Server (`[Ext].[CacheSspMonitoreoRaw]`):** sobrevive reinicios de IIS/servidor sin obligar al usuario a esperar al SSP externo.
    /// - **Sincronización programada SSP (2 ventanas diarias):** un worker en segundo plano actualiza la cartera y el snapshot `tipo=1` únicamente a las **06:00 a. m.** y **01:20 p. m.** (hora de Perú, `SspApi:SyncScheduleTimes`). Fuera de esos horarios se sirve el 100 % de las consultas desde RAM/SQL Server sin llamar al SSP externo.
    /// - **Frescura en tiempo real (0 s) de datos locales:** cualquier cambio en riesgos, priorizados, compromisos, fichas de destrabe o alertas invalida la caché al instante.
    /// - **Detalle automático (`incluirDetalle`):** si se omite, vale `false` en carga nacional (`idProyecto == null`, ideal para pines) y `true` cuando se consulta un proyecto puntual (`idProyecto != null`, clic en un pin).
    /// - **Cabeceras de diagnóstico:** `ETag`, `X-Data-Source` (`MEMORY_L1` | `SQL_L2` | `SSP_LIVE`), `X-Ssp-Updated-At`, `X-Ssp-Next-Update-At`, `X-Total-Count` y `Server-Timing`.
    /// </remarks>
    /// <param name="tipo">Sección SSP (1 = Datos Generales y Ubicación, 2 = Financiamiento, 3 = Contratos, 4 = Avances, 5 = Liquidación, 6 = Adelantos, 7 = Cartas Fianza, 8 = Valorizaciones, 9 = Ampliaciones, 10 = Metas). Por defecto: 1.</param>
    /// <param name="idProyecto">Opcional. ID interno del proyecto en SSP. Si se omite, devuelve TODOS los proyectos del país sin paginación.</param>
    /// <param name="ubigeo">Filtro opcional por código UBIGEO INEI por prefijo: 2 dígitos (departamento, ej. `08`), 4 dígitos (provincia, ej. `0812`), 6 dígitos (distrito, ej. `081202`) o 10 dígitos (centro poblado).</param>
    /// <param name="departamento">Filtro opcional sobre la cartera nacional por departamento (compara contra `depa`, insensible a mayúsculas). Ej.: `CUSCO`.</param>
    /// <param name="provincia">Filtro opcional por provincia (compara contra `prov`).</param>
    /// <param name="distrito">Filtro opcional por distrito (compara contra `dist`).</param>
    /// <param name="nivelRiesgo">Filtro opcional por nivel de riesgo: `CRÍTICO`, `ALTA`, `MODERADA`, `BAJA`, `SIN RIESGOS REGISTRADOS` (o `SIN_RIESGO`) y `ALTOS` (`CRÍTICO` + `ALTA`).</param>
    /// <param name="tipoCompromiso">Filtro opcional por tipo de compromiso en bandeja: `Compromiso` o `Contingencia`.</param>
    /// <param name="soloPriorizados">Si es `true`, devuelve únicamente proyectos marcados como priorizados en la plataforma.</param>
    /// <param name="soloConRiesgos">Si es `true`, devuelve únicamente proyectos que tienen al menos un riesgo activo.</param>
    /// <param name="soloConCompromisosPendientes">Si es `true`, devuelve únicamente proyectos con compromisos pendientes, en curso o vencidos.</param>
    /// <param name="soloParalizadas">Si es `true`, devuelve únicamente proyectos identificados como obras paralizadas (ficha de destrabe activa o estado SSP paralizado/suspendido).</param>
    /// <param name="incluirDetalle">Opcional. Si se omite, es `false` en carga nacional (`idProyecto == null`) y `true` cuando se envía `idProyecto`. En `false` omite `riesgo.items[]`, `compromisos.items[]` y `obrasParalizadas.detalle` manteniendo todos los contadores y colores.</param>
    /// <param name="soloActivos">Opcional. Por defecto `true` en carga nacional (`idProyecto == null`) para devolver únicamente los proyectos de la cartera activa (excluye desactivados, convenios/contratos resueltos, transferencias, post ejecución, concluidos y liquidados). Enviar `false` para incluir todo el histórico SSP.</param>
    /// <param name="bypassCache">Por defecto `false`. Si es `true`, omite L1/L2 y consulta directamente al SSP y SQL Server.</param>
    /// <param name="ct">Token de cancelación HTTP.</param>
    /// <response code="200">Lista completa de proyectos activos del país en formato SSP enriquecido dentro del envelope `{ success, message, data, errors }`.</response>
    /// <response code="304">Sin modificaciones respecto al `ETag` enviado en `If-None-Match`.</response>
    /// <response code="400">Parámetro `tipo` fuera del rango permitido (1..10).</response>
    [HttpGet("monitoreo")]
    [ProducesResponseType(typeof(SspApiResponse<IReadOnlyList<JsonObject>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetMonitoreoEnriquecido(
        [FromQuery] int tipo = 1,
        [FromQuery] int? idProyecto = null,
        [FromQuery] string? ubigeo = null,
        [FromQuery] string? departamento = null,
        [FromQuery] string? provincia = null,
        [FromQuery] string? distrito = null,
        [FromQuery] string? nivelRiesgo = null,
        [FromQuery] string? tipoCompromiso = null,
        [FromQuery] bool? soloPriorizados = null,
        [FromQuery] bool? soloConRiesgos = null,
        [FromQuery] bool? soloConCompromisosPendientes = null,
        [FromQuery] bool? soloParalizadas = null,
        [FromQuery] bool? incluirDetalle = null,
        [FromQuery] bool? soloActivos = null,
        [FromQuery] bool bypassCache = false,
        CancellationToken ct = default)
    {
        var filter = new PnsrMonitoreoFilter(
            Ubigeo: ubigeo,
            Departamento: departamento,
            Provincia: provincia,
            Distrito: distrito,
            NivelRiesgo: nivelRiesgo,
            TipoCompromiso: tipoCompromiso,
            SoloPriorizados: soloPriorizados,
            SoloConRiesgos: soloConRiesgos,
            SoloConCompromisosPendientes: soloConCompromisosPendientes,
            SoloParalizadas: soloParalizadas,
            IncluirDetalle: incluirDetalle,
            SoloActivos: soloActivos,
            BypassCache: bypassCache);

        var result = await monitoreoService.GetMonitoreoSspEnriquecidoRawAsync(tipo, idProyecto, filter, ct);

        var nextUpdateUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(timeProvider.GetUtcNow(), sspOptions.Value);
        Response.Headers.ETag = result.ETag;
        Response.Headers.CacheControl = "private, no-cache";
        Response.Headers["X-Data-Source"] = result.DataSource;
        Response.Headers["X-Ssp-Updated-At"] = result.SspUpdatedAtUtc.ToString("O");
        Response.Headers["X-Ssp-Next-Update-At"] = nextUpdateUtc.ToString("O");
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["Server-Timing"] = $"total;dur={result.ElapsedMs}";

        var ifNoneMatch = Request.Headers.IfNoneMatch.ToString();
        if (!bypassCache && !string.IsNullOrWhiteSpace(ifNoneMatch)
            && string.Equals(ifNoneMatch.Trim(), result.ETag, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return File(result.JsonBytes, "application/json; charset=utf-8");
    }
}

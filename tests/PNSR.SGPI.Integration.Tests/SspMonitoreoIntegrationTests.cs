using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Api.Middleware;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices.Ssp;
using PNSR.SGPI.Infrastructure.Services;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class SspMonitoreoIntegrationTests
{
    [Fact]
    public async Task SspTokenProvider_CacheaToken_Y_SoloHaceUnLoginAnteConcurrencia()
    {
        var loginCalls = 0;
        var handler = new StubHttpMessageHandler(async (req, _) =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("auth/login", StringComparison.OrdinalIgnoreCase))
            {
                Interlocked.Increment(ref loginCalls);
                await Task.Delay(30);
                var json = """
                {
                  "success": true,
                  "message": "OK",
                  "data": {
                    "token": "jwt-ssp-token-001",
                    "expiresAt": "2099-01-01T00:00:00Z",
                    "usuarioId": 3021,
                    "nombre": "USUARIO PRUEBA",
                    "cargo": "PNSR",
                    "flagJunin": false
                  },
                  "errors": []
                }
                """;
                return JsonResponse(HttpStatusCode.OK, json);
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var options = Options.Create(new SspOptions
        {
            BaseUrl = "https://monitoreo.vivienda.gob.pe/api/v1",
            Usuario = "rquispe",
            Clave = "secret",
            TokenSafetyMarginSeconds = 300
        });

        using var provider = new SspTokenProvider(
            new SingleClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://monitoreo.vivienda.gob.pe/api/v1/") }),
            options,
            TimeProvider.System,
            NullLogger<SspTokenProvider>.Instance);

        var tasks = Enumerable.Range(0, 8).Select(_ => provider.GetTokenAsync()).ToArray();
        var tokens = await Task.WhenAll(tasks);

        Assert.All(tokens, t => Assert.Equal("jwt-ssp-token-001", t));
        Assert.Equal(1, loginCalls);
    }

    [Fact]
    public async Task SspMonitoreoHttpClient_RenuevaTokenTras401_Y_DeserializaContratoRealTipo1()
    {
        var requestCount = 0;
        var handler = new StubHttpMessageHandler((req, _) =>
        {
            requestCount++;
            if (requestCount == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            }

            Assert.Equal("Bearer", req.Headers.Authorization?.Scheme);
            Assert.Equal("token-renovado", req.Headers.Authorization?.Parameter);

            var body = """
            {
              "success": true,
              "message": "OK",
              "data": [
                {
                  "idProyecto": 26603,
                  "subsector": "PNSR",
                  "subprograma": "UNIDAD TECNICA DE GESTION TERRITORIAL",
                  "anio": 2013,
                  "codSnip": 170664,
                  "codigoUnificado": 2225972,
                  "nomProyecto": "MEJORAMIENTO DEL SISTEMA DE AGUA POTABLE DE CHINCHEROS",
                  "unidadEjecutora": "MUNICIPALIDAD PROVINCIAL DE CHINCHEROS",
                  "ubigeo": " 0306010001",
                  "depa": "APURIMAC",
                  "prov": "CHINCHEROS",
                  "dist": "CHINCHEROS",
                  "ccpp": "CHINCHEROS",
                  "vTipoUbicacion": "UTM",
                  "dCoordenada1": 638141,
                  "dCoordenada2": 8505245,
                  "vCuadrante": "18",
                  "poblacionSnip": 3969,
                  "modalidadFinanciamiento": "Transferencia",
                  "tipoProyecto": "OBRA",
                  "tipoInversion": null,
                  "ambito": "Rural",
                  "flagEmergencia": "NO",
                  "flagReconstruccion": "SI",
                  "flagServicio": "NO"
                }
              ],
              "errors": []
            }
            """;
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, body));
        });

        var tokenProvider = new FakeTokenProvider("token-viejo", "token-renovado");
        var client = new SspMonitoreoHttpClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://monitoreo.vivienda.gob.pe/api/v1/") },
            tokenProvider,
            Options.Create(new SspOptions { MaxRetryAttempts = 1 }),
            NullLogger<SspMonitoreoHttpClient>.Instance);

        var items = await client.ObtenerDatosGeneralesAsync(idProyecto: 26603);

        Assert.Equal(2, requestCount);
        Assert.Equal(1, tokenProvider.Invalidations);
        var p = Assert.Single(items);
        Assert.Equal(26603, p.IdProyecto);
        Assert.Equal(2225972, p.CodigoUnificado);
        Assert.Equal(170664, p.CodSnip);
        Assert.False(p.FlagEmergencia);
        Assert.True(p.FlagReconstruccion);
    }

    [Fact]
    public async Task SspMonitoreoHttpClient_LanzaExcepcionCuandoSuccessEsFalse()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, """
            { "success": false, "message": "Error", "data": [], "errors": ["Tipo inválido"] }
            """)));

        var client = new SspMonitoreoHttpClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://monitoreo.vivienda.gob.pe/api/v1/") },
            new FakeTokenProvider("token-ok", "token-ok"),
            Options.Create(new SspOptions()),
            NullLogger<SspMonitoreoHttpClient>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => client.ObtenerValorizacionesAsync());
        Assert.Contains("Tipo inválido", ex.Message);
    }

    [Fact]
    public async Task SspSincronizacionService_PaginaSeccionUnoAMuchosPorProyectosDistintos()
    {
        // pageSize = 2 proyectos:
        // Página 1 tiene 4 filas pertenecientes a 2 proyectos distintos (101 y 102) -> debe continuar a Página 2
        // Página 2 tiene 1 fila perteneciente a 1 proyecto distinto (103 < pageSize) -> debe detenerse
        var fakeClient = new FakeSspMonitoreoClient(page => page switch
        {
            1 =>
            [
                new SspProyectoCartaFianzaDto(101, "BANCO A", "CF-1", "Fiel Cumplimiento", null, null, 100m, 10m, true, null, -5, null),
                new SspProyectoCartaFianzaDto(101, "BANCO A", "CF-2", "Adelanto Directo", null, null, 200m, 20m, true, null, 15, null),
                new SspProyectoCartaFianzaDto(102, "BANCO B", "CF-3", "Fiel Cumplimiento", null, null, 300m, 10m, false, null, 30, null),
                new SspProyectoCartaFianzaDto(102, "BANCO B", "CF-4", "Adelanto Materiales", null, null, 400m, 20m, true, null, 45, null),
            ],
            2 =>
            [
                new SspProyectoCartaFianzaDto(103, "BANCO C", "CF-5", "Fiel Cumplimiento", null, null, 500m, 10m, true, null, 60, null),
            ],
            _ => []
        });

        var service = new SspSincronizacionService(
            fakeClient,
            Options.Create(new SspOptions { DefaultPageSize = 2, MaxPagesGuard = 10 }),
            TimeProvider.System,
            NullLogger<SspSincronizacionService>.Instance);

        var result = await service.SincronizarSeccionAsync(SspSeccionTipo.CartasFianza, pageSize: 2);

        Assert.True(result.EsSeccionUnoAMuchos);
        Assert.Equal(2, result.PaginasConsultadas);
        Assert.Equal(5, result.TotalFilasObtenidas);
        Assert.Equal(3, result.TotalProyectosDistintos);
    }

    [Fact]
    public void SspMonitoreoSspClient_ConvierteUtmPeruAWgs84_Y_SanitizaNarrativa()
    {
        // Chincheros, Apurímac (Zona 18 Sur) del ejemplo oficial de la documentación SSP
        var (lat, lng) = SspMonitoreoSspClient.ConvertUtmPeruToWgs84(638141m, 8505245m, "18");

        Assert.NotNull(lat);
        Assert.NotNull(lng);
        Assert.InRange(lat!.Value, -13.60, -13.45);
        Assert.InRange(lng!.Value, -73.80, -73.65);

        var limpio = SspMonitoreoSspClient.SanitizeNarrative("Obra en ejecución<br>Pendiente valorización<br/><b>OK</b>");
        Assert.Equal("Obra en ejecución\nPendiente valorización\nOK", limpio);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_MapeaErrorPermisosDiscoA500_SinFiltrarRuta()
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new UnauthorizedAccessException("Access to the path 'C:\\inetpub\\wwwroot\\pnsr-api\\App_Data\\Evidencias' is denied."),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/reportes/bitacora";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var payload = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("inetpub", payload, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("storage-permission", payload);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_MapeaHttpRequestExceptionA502()
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new HttpRequestException("Upstream SSP down"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Path = "/api/integraciones/ssp/sincronizar/1";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status502BadGateway, context.Response.StatusCode);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => responder(request, cancellationToken);
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class FakeTokenProvider(string initialToken, string refreshedToken) : ISspTokenProvider
    {
        private string _current = initialToken;
        public int Invalidations { get; private set; }

        public Task<string> GetTokenAsync(bool forceRefresh = false, CancellationToken ct = default)
        {
            if (forceRefresh) _current = refreshedToken;
            return Task.FromResult(_current);
        }

        public Task InvalidateTokenAsync(string? rejectedToken, CancellationToken ct = default)
        {
            Invalidations++;
            _current = refreshedToken;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSspMonitoreoClient(
        Func<int, IReadOnlyList<SspProyectoCartaFianzaDto>> pageProvider) : ISspMonitoreoClient
    {
        public Task<IReadOnlyList<T>> ConsultarSeccionAsync<T>(
            SspSeccionTipo tipo, int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default)
        {
            var data = pageProvider(pageNumber ?? 1);
            return Task.FromResult<IReadOnlyList<T>>(data.Cast<T>().ToList());
        }

        public Task<IReadOnlyList<SspProyectoDatosGeneralesDto>> ObtenerDatosGeneralesAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoDatosGeneralesDto>>([]);
        public Task<IReadOnlyList<SspProyectoFinanciamientoDto>> ObtenerFinanciamientoAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoFinanciamientoDto>>([]);
        public Task<IReadOnlyList<SspProyectoContratoDto>> ObtenerContratosAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoContratoDto>>([]);
        public Task<IReadOnlyList<SspProyectoAvanceSeguimientoDto>> ObtenerAvancesSeguimientoAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoAvanceSeguimientoDto>>([]);
        public Task<IReadOnlyList<SspProyectoLiquidacionDto>> ObtenerLiquidacionAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoLiquidacionDto>>([]);
        public Task<IReadOnlyList<SspProyectoAdelantoDto>> ObtenerAdelantosAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoAdelantoDto>>([]);
        public Task<IReadOnlyList<SspProyectoCartaFianzaDto>> ObtenerCartasFianzaAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult(pageProvider(pageNumber ?? 1));
        public Task<IReadOnlyList<SspProyectoValorizacionDto>> ObtenerValorizacionesAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoValorizacionDto>>([]);
        public Task<IReadOnlyList<SspProyectoAmpliacionPresupuestoDto>> ObtenerAmpliacionesPresupuestosAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoAmpliacionPresupuestoDto>>([]);
        public Task<IReadOnlyList<SspProyectoMetaSaneamientoDto>> ObtenerMetasSaneamientoAsync(int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SspProyectoMetaSaneamientoDto>>([]);
    }
}

using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using PNSR.SGPI.Api.Controllers;
using PNSR.SGPI.Infrastructure;
using PNSR.SGPI.Infrastructure.Configuration;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class SspHttpHandlerFallbackTests
{
    [Theory]
    [InlineData("192.168.136.230", true)]
    [InlineData("192.168.74.34", true)]
    [InlineData("10.0.0.1", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.254", true)]
    [InlineData("169.254.1.1", true)]
    [InlineData("::ffff:192.168.136.230", true)]
    [InlineData("119.8.159.73", false)]
    [InlineData("119.8.159.101", false)]
    [InlineData("119.8.159.53", false)]
    [InlineData("190.187.197.56", false)]
    [InlineData("172.15.0.1", false)]
    [InlineData("172.32.0.1", false)]
    [InlineData("8.8.8.8", false)]
    public void IsPrivateIpv4_ClassifiesAddressesCorrectly(string ipText, bool expectedPrivate)
    {
        var ip = IPAddress.Parse(ipText);
        Assert.Equal(expectedPrivate, DependencyInjection.IsPrivateIpv4(ip));
    }

    [Fact]
    public void SspOptions_HasDefaultWafFallbackIps_AndDisablesGeovisorBypass()
    {
        var opts = new SspOptions();

        Assert.False(opts.AllowGeovisorBypassCache);
        Assert.Contains("119.8.159.73", opts.FallbackIps);
        Assert.Contains("119.8.159.101", opts.FallbackIps);
        Assert.Contains("119.8.159.53", opts.FallbackIps);
    }

    [Fact]
    public void CreateSspSocketsHttpHandler_WithFallbackIps_ConfiguresDecompressionAndConnectCallback()
    {
        using var handler = DependencyInjection.CreateSspSocketsHttpHandler(new SspOptions
        {
            BaseUrl = "https://monitoreo.vivienda.gob.pe/api/v1",
            FallbackIps = ["119.8.159.73", "invalid-ip", "119.8.159.73", "119.8.159.101"]
        });

        Assert.Equal(DecompressionMethods.All, handler.AutomaticDecompression);
        Assert.Equal(TimeSpan.FromMinutes(5), handler.PooledConnectionLifetime);
        Assert.NotNull(handler.ConnectCallback);
    }

    [Fact]
    public void CreateSspSocketsHttpHandler_WithEmptyFallbackIps_LeavesDefaultConnectCallback()
    {
        using var handler = DependencyInjection.CreateSspSocketsHttpHandler(new SspOptions
        {
            BaseUrl = "https://monitoreo.vivienda.gob.pe/api/v1",
            FallbackIps = []
        });

        Assert.Equal(DecompressionMethods.All, handler.AutomaticDecompression);
        Assert.Null(handler.ConnectCallback);
    }

    [Fact]
    public async Task CreateSspSocketsHttpHandler_WhenDnsFails_FallsBackToConfiguredIpKeepingHostHeader()
    {
        // Servidor TCP local efímero que responde HTTP 200 devolviendo el header Host recibido
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var serverTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buf = new byte[4096];
            var read = await stream.ReadAsync(buf);
            var reqText = Encoding.ASCII.GetString(buf, 0, read);
            var body = Encoding.UTF8.GetBytes(reqText);
            var header = Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header);
            await stream.WriteAsync(body);
        });

        // Dominio inexistente (.invalid según RFC 2606) -> DNS falla -> debe conectar a FallbackIps (127.0.0.1)
        const string fakeHost = "ssp-test-fallback.invalid";
        using var handler = DependencyInjection.CreateSspSocketsHttpHandler(new SspOptions
        {
            BaseUrl = $"http://{fakeHost}:{port}/api/v1",
            FallbackIps = ["127.0.0.1"]
        });
        using var http = new HttpClient(handler);

        var response = await http.GetAsync($"http://{fakeHost}:{port}/api/v1/health");
        var echoedRequest = await response.Content.ReadAsStringAsync();
        await serverTask;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"Host: {fakeHost}:{port}", echoedRequest, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PnsrMonitoreoController_IsAllowAnonymous_ForPublicGeovisorAccess()
    {
        var attr = typeof(PnsrMonitoreoController).GetCustomAttribute<AllowAnonymousAttribute>();
        Assert.NotNull(attr);
    }
}

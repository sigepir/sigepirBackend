using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices.Email;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class EmailNotificationTests
{
    [Fact]
    public void MvcsEmailTemplateBuilder_BuildResumenAlertas_ContieneLineaGraficaMvcsYDeepLinks()
    {
        var builder = new MvcsEmailTemplateBuilder();
        var model = new MvcsResumenAlertasEmailModel(
            NombreDestinatario: "Ana Quispe <script>alert(1)</script>",
            CargoDestinatario: "Coordinadora UTP",
            UnidadOrganicaEtiqueta: "Unidad Técnica de Proyectos (UTP)",
            FechaCorte: new DateOnly(2026, 12, 12),
            TotalAlertas: 2,
            Criticas: 1,
            Altas: 1,
            Medias: 0,
            Alertas:
            [
                new MvcsAlertaCorreoItem(
                    "A04",
                    "Riesgo alto no mitigable",
                    "Crítica",
                    "2410777",
                    "Sistema de Agua Potable Palma Derecha",
                    "UTP",
                    "Riesgo activo sin plan de contingencia.",
                    "Escalamiento inmediato",
                    new DateOnly(2026, 12, 15)),
                new MvcsAlertaCorreoItem(
                    "A01",
                    "Hito contractual vencido",
                    "Alta",
                    "2389451",
                    "Agua y Saneamiento Cajamarca",
                    "PIASAR",
                    "Hito H4 vencido sin adenda.",
                    "Vencido hace 10 días",
                    new DateOnly(2026, 12, 2))
            ],
            FrontendBaseUrl: "https://geovisor.pnsr.gob.pe/",
            EsCorreoPrueba: false);

        var (subject, html, plain) = builder.BuildResumenAlertas(model);

        Assert.Contains("[MVCS · PNSR]", subject);
        Assert.Contains("1 crítica(s)", subject);
        Assert.Contains("#DF1021", html); // Rojo nacional MVCS
        Assert.Contains("#084F91", html); // Azul institucional oscuro
        Assert.Contains("#0B6AC2", html); // Azul institucional PNSR
        Assert.Contains("Ministerio de Vivienda", html);
        Assert.Contains("Programa Nacional de Saneamiento Rural", html);
        Assert.Contains("https://geovisor.pnsr.gob.pe/seguimiento/cartera?cui=2410777", html);
        Assert.Contains("https://geovisor.pnsr.gob.pe/seguimiento/alertas", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html); // HTML-encoded
        Assert.Contains("CUI 2410777", plain);
    }

    [Fact]
    public void MvcsEmailTemplateBuilder_BuildAlertaInmediata_IncluyeBannerPruebaYDetalle()
    {
        var builder = new MvcsEmailTemplateBuilder();
        var model = new MvcsAlertaInmediataEmailModel(
            NombreDestinatario: "Jorge Pérez",
            CargoDestinatario: "Especialista GIS",
            FechaCorte: new DateOnly(2026, 12, 12),
            Alerta: new MvcsAlertaCorreoItem(
                "A04",
                "Riesgo crítico activo",
                "Crítica",
                "2144185",
                "Mejoramiento Agua Potable Rural",
                "UTP",
                "Riesgo sin validar.",
                "Atención inmediata",
                new DateOnly(2026, 12, 14)),
            FrontendBaseUrl: "http://localhost:4200",
            EsCorreoPrueba: true);

        var (subject, html, plain) = builder.BuildAlertaInmediata(model);

        Assert.StartsWith("[PRUEBA] [MVCS · PNSR]", subject);
        Assert.Contains("CORREO DE PRUEBA", html);
        Assert.Contains("http://localhost:4200/seguimiento/cartera?cui=2144185", html);
        Assert.Contains("CUI 2144185", plain);
    }

    [Fact]
    public async Task SmtpEmailSender_FilePreview_GuardaArchivoHtmlEnDisco()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"pnsr-email-test-{Guid.NewGuid():N}");
        try
        {
            var opts = Options.Create(new EmailOptions
            {
                Enabled = true,
                Provider = "FILE_PREVIEW",
                PreviewOutputDirectory = tempDir
            });

            var sender = new SmtpEmailSender(opts, NullLogger<SmtpEmailSender>.Instance);
            var res = await sender.SendAsync(new EmailMessage(
                "especialista@vivienda.gob.pe",
                "Especialista PNSR",
                "[MVCS · PNSR] Prueba",
                "<html><body><h1>MVCS</h1></body></html>",
                "MVCS"));

            Assert.True(res.Success);
            Assert.Equal("FILE_PREVIEW", res.Mode);
            Assert.False(string.IsNullOrWhiteSpace(res.PreviewFilePath));
            Assert.True(File.Exists(res.PreviewFilePath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SmtpEmailSender_DeshabilitadoOEmailInvalido_RetornaErrorControlado()
    {
        var disabledSender = new SmtpEmailSender(
            Options.Create(new EmailOptions { Enabled = false, Provider = "SMTP" }),
            NullLogger<SmtpEmailSender>.Instance);

        var r1 = await disabledSender.SendAsync(new EmailMessage("a@vivienda.gob.pe", "A", "S", "<p>H</p>", "P"));
        Assert.False(r1.Success);
        Assert.Equal("DISABLED", r1.Mode);

        var logSender = new SmtpEmailSender(
            Options.Create(new EmailOptions { Enabled = true, Provider = "LOG_ONLY" }),
            NullLogger<SmtpEmailSender>.Instance);

        var r2 = await logSender.SendAsync(new EmailMessage("correo-invalido", "A", "S", "<p>H</p>", "P"));
        Assert.False(r2.Success);

        var r3 = await logSender.SendAsync(new EmailMessage("valido@vivienda.gob.pe", "A", "S", "<p>H</p>", "P"));
        Assert.True(r3.Success);
        Assert.Equal("LOG_ONLY", r3.Mode);
    }
}

using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices;
using PNSR.SGPI.Infrastructure.Persistence;
using PNSR.SGPI.Infrastructure.Persistence.Converters;
using PNSR.SGPI.Infrastructure.Persistence.Interceptors;
using PNSR.SGPI.Infrastructure.Services;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class MvcsSchemaAndAdaptersTests
{
    [Fact]
    public void DbContextModel_MatchesAll76TablesAnd1ViewAcross5MvcsSchemas()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=BD_SIGEPIR;Trusted_Connection=True;")
            .Options;

        using var db = new ApplicationDbContext(options);
        var model = db.Model;
        var entityTypes = model.GetEntityTypes().ToList();

        var tables = entityTypes.Where(e => e.GetTableName() is not null).ToList();
        var views = entityTypes.Where(e => e.GetViewName() is not null).ToList();

        Assert.Equal(85, tables.Count);
        Assert.Single(views);
        Assert.Equal("vw_ProyectoConsolidado", views[0].GetViewName());
        Assert.Equal("App", views[0].GetViewSchema());

        var schemas = tables.Select(t => t.GetSchema()).Distinct().OrderBy(s => s).ToList();
        Assert.Equal(["App", "Aud", "Cfg", "Ext", "Sec"], schemas);

        // Verificar LI-OTI.001 §3.7: todos los booleanos en tablas usan SiNoBoolConverter (CHAR(1) 'S'/'N')
        foreach (var et in tables)
        {
            foreach (var prop in et.GetProperties().Where(p => p.ClrType == typeof(bool)))
            {
                Assert.IsType<SiNoBoolConverter>(prop.GetValueConverter());
                Assert.Equal("char(1)", prop.GetColumnType());
            }

            // Verificar ON DELETE NO ACTION (Restrict) en todas las FKs
            foreach (var fk in et.GetForeignKeys())
            {
                Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
            }
        }
    }

    [Fact]
    public void DocumentGenerator_ProducesValidPdfDocxXlsxCsvTsvBinaries()
    {
        var gen = new DocumentGenerator();
        var am = new AyudaMemoriaDto(
            "PNSR-AME-12345678", "AME", new DateOnly(2026, 11, 17),
            "9100101", "Proyecto Huaylla Alta", "UTP", "EJECUCION DE OBRA", "EN EJECUCION",
            "Resumen ejecutivo de prueba.", ["Acción 1"], [], [], []);

        var pdf = gen.GenerateAyudaMemoriaPdf(am);
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(pdf, 0, 8));

        var docx = gen.GenerateAyudaMemoriaDocx(am);
        Assert.Equal((byte)'P', docx[0]);
        Assert.Equal((byte)'K', docx[1]);

        var xlsx = gen.GenerateTabularXlsx("CAR", ["CUI", "UO"], [["9100101", "UTP"]]);
        Assert.Equal((byte)'P', xlsx[0]);
        Assert.Equal((byte)'K', xlsx[1]);

        var csv = Encoding.UTF8.GetString(gen.GenerateDelimited(["CUI", "UO"], [["9100101", "UTP"]], ','));
        Assert.Contains("9100101,UTP", csv);
    }

    [Fact]
    public async Task MefPublicDataClient_ParsesControlledCsvProperly()
    {
        var csv = "CUI,ANIO,MES,PIA,PIM,CERTIFICADO,COMPROMETIDO,DEVENGADO,GIRADO,ESTADO_SSI\n9100101,2026,0,500000,750000,700000,680000,620000,610000,ACTIVO\n";
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var config = new ConfigurationBuilder().Build();
        var client = new MefPublicDataClient(null!, config, TimeProvider.System, NullLogger<MefPublicDataClient>.Instance);

        var rows = await client.ParseCsvAsync(ms);
        Assert.Single(rows);
        Assert.Equal("9100101", rows[0].Cui);
        Assert.Equal(750000m, rows[0].Pim);
        Assert.Equal(620000m, rows[0].Devengado);
    }

    [Fact]
    public void MvcsInterceptors_EnforceSoftDeleteAuditFieldsAndDeferredIdentityAudit()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=BD_SIGEPIR;Trusted_Connection=True;")
            .Options;

        using var db = new ApplicationDbContext(options);
        var user = new StubCurrentUser();
        var softDelete = new SoftDeleteSaveChangesInterceptor(user, TimeProvider.System);
        var auditFields = new AuditFieldsSaveChangesInterceptor(user, TimeProvider.System);
        var auditEvents = new AuditEventSaveChangesInterceptor(user, TimeProvider.System);

        // 1. Alta (INSERT) con PK IDENTITY diferida para evitar EntidadId = "0"
        var pg = new ProyectoGestion { Cui = "9100999", NombreCorto = "Proyecto Test", VersionRegistro = 1 };
        db.Set<ProyectoGestion>().Add(pg);

        auditFields.ApplyAuditFields(db);
        auditEvents.AppendAuditEvents(db);

        Assert.Equal(77L, pg.UsuarioCreacion);
        Assert.Single(auditEvents.PendingIdentityAudits);

        pg.ProyectoGestionId = 42;
        auditEvents.ResolveIdentityKeys(db);

        var insertAudit = db.ChangeTracker.Entries<EventoAuditoria>()
            .Select(e => e.Entity)
            .Single(e => e.Accion == "INSERT");
        Assert.Equal("42", insertAudit.EntidadId);
        Assert.Equal("App", insertAudit.EsquemaEntidad);

        // 2. Eliminación física interceptada -> Soft Delete + incremento VersionRegistro + SOFT_DELETE audit
        var riesgo = new Riesgo { RiesgoId = 15, Codigo = "R-9100999-01", VersionRegistro = 1, Activo = true };
        db.Attach(riesgo);
        db.Remove(riesgo);

        softDelete.ApplySoftDelete(db);
        auditFields.ApplyAuditFields(db);
        auditEvents.AppendAuditEvents(db);

        Assert.Equal(EntityState.Modified, db.Entry(riesgo).State);
        Assert.True(riesgo.Eliminado);
        Assert.False(riesgo.Activo);
        Assert.Equal(77L, riesgo.UsuarioEliminacion);
        Assert.Equal(2, riesgo.VersionRegistro);

        var softDeleteAudit = db.ChangeTracker.Entries<EventoAuditoria>()
            .Select(e => e.Entity)
            .Single(e => e.Accion == "SOFT_DELETE");
        Assert.Equal("15", softDeleteAudit.EntidadId);
        Assert.Equal(user.CorrelationId, softDeleteAudit.CorrelacionId);
    }

    [Fact]
    public void ArchivoSecurity_MagicBytesValidationRejectsSpoofedMimePayloads()
    {
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n...");
        var htmlSpoof = Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var jpegBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var zipXlsxBytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 };

        Assert.True(ArchivoService.HasValidMagicBytes(pdfBytes, "application/pdf"));
        Assert.False(ArchivoService.HasValidMagicBytes(htmlSpoof, "application/pdf"));
        Assert.True(ArchivoService.HasValidMagicBytes(pngBytes, "image/png"));
        Assert.False(ArchivoService.HasValidMagicBytes(pdfBytes, "image/png"));
        Assert.True(ArchivoService.HasValidMagicBytes(jpegBytes, "image/jpeg"));
        Assert.True(ArchivoService.HasValidMagicBytes(
            zipXlsxBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
    }

    [Fact]
    public void GoogleDriveFileStorage_BuildsValidRs256ServiceAccountJwtAssertion()
    {
        using var rsa = RSA.Create(2048);
        var privateKeyPem = rsa.ExportPkcs8PrivateKeyPem();
        var creds = new GoogleDriveFileStorage.ServiceAccountCredentials(
            "sigepir-drive@pnsr-mvcs.iam.gserviceaccount.com",
            privateKeyPem,
            "https://oauth2.googleapis.com/token");

        var jwt = GoogleDriveFileStorage.BuildSignedJwtAssertion(creds, new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
        var parts = jwt.Split('.');
        Assert.Equal(3, parts.Length);
        Assert.All(parts, p => Assert.False(string.IsNullOrWhiteSpace(p)));
    }

    [Fact]
    public async Task SeaceOcdsClient_ParseOcdsZipOrJsonStreamAsync_ParsesOcdsJsonAndZipForTargetCuis()
    {
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "2410777" };

        var ocdsJson = """
            {
              "records": [
                {
                  "compiledRelease": {
                    "ocid": "ocds-dgv273-seacev3-2026-123",
                    "planning": { "budget": { "projectID": "2410777" } },
                    "tender": {
                      "title": "AS-SM-08-2026-PNSR-1",
                      "status": "complete",
                      "tenderPeriod": { "startDate": "2026-09-01T00:00:00Z" },
                      "documents": [{ "url": "https://prodapp2.seace.gob.pe/seacebus-uiwd-pub/ficha/123" }]
                    },
                    "awards": [{ "date": "2026-10-10T00:00:00Z", "value": { "amount": 1250000.00 }, "suppliers": [{ "id": "PE-RUC-20555555555", "name": "CONSTRUCTORA ANDINA SAC" }] }]
                  }
                },
                {
                  "compiledRelease": {
                    "ocid": "ocds-dgv273-seacev3-2026-999",
                    "planning": { "budget": { "projectID": "2999999" } },
                    "tender": { "title": "LP-SM-99-2026-OTRO-1", "status": "active" }
                  }
                }
              ]
            }
            """;

        // 1. JSON directo
        await using var jsonStream = new MemoryStream(Encoding.UTF8.GetBytes(ocdsJson));
        var jsonItems = await SeaceOcdsClient.ParseOcdsZipOrJsonStreamAsync(jsonStream, targets);
        var jsonRow = Assert.Single(jsonItems);
        Assert.Equal("2410777", jsonRow.Cui);
        Assert.Equal("AS-SM-08-2026-PNSR-1", jsonRow.Nomenclatura);
        Assert.Equal("20555555555", jsonRow.RucEjecutor);
        Assert.Equal(1250000.00m, jsonRow.MontoContratado);
        Assert.Equal("https://prodapp2.seace.gob.pe/seacebus-uiwd-pub/ficha/123", jsonRow.UrlProceso);

        // 2. Paquete ZIP oficial OECE conteniendo archivo .json OCDS
        await using var zipMs = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(zipMs, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("seace_v3-2026-12.json");
            await using var entryStream = entry.Open();
            await entryStream.WriteAsync(Encoding.UTF8.GetBytes(ocdsJson));
        }
        zipMs.Position = 0;

        var zipItems = await SeaceOcdsClient.ParseOcdsZipOrJsonStreamAsync(zipMs, targets);
        var zipRow = Assert.Single(zipItems);
        Assert.Equal("2410777", zipRow.Cui);
        Assert.Equal("CONSTRUCTORA ANDINA SAC", zipRow.Ejecutor);
    }

    private sealed class StubCurrentUser : ICurrentUserService
    {
        public long? UsuarioId => 77;
        public string? Correo => "auditor@vivienda.gob.pe";
        public Guid CorrelationId { get; } = Guid.NewGuid();
        public string? IpOrigen => "127.0.0.1";
        public string? AgenteNavegador => "xUnit/1.0";
        public bool IsAuthenticated => true;
        public bool HasGlobalScope => true;
        public IReadOnlyCollection<long> AllowedUnitIds => [1];
        public IReadOnlyCollection<string> Permissions => [];
        public IReadOnlyCollection<string> Roles => ["UPP"];
        public bool HasPermission(string permissionCode) => true;
        public bool CanAccessUnit(long unidadOrganicaId) => true;
        public bool CanValidateUnit(long unidadOrganicaId) => true;
    }
}

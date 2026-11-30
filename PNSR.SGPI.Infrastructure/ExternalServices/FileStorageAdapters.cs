using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Adaptador local de desarrollo para IFileStorage (Decisión D7).
/// Almacena binarios en carpeta local y calcula SHA-256 para verificación de integridad.
/// </summary>
public sealed class LocalDevFileStorage : IFileStorage
{
    private readonly string _rootPath;
    public string ProviderName => "LOCAL_DEV";

    public LocalDevFileStorage(IConfiguration configuration)
    {
        var configuredPath = configuration["FileStorage:LocalRootPath"];
        _rootPath = !string.IsNullOrWhiteSpace(configuredPath)
            ? configuredPath
            : Path.Combine(AppContext.BaseDirectory, "App_Data", "Evidencias");
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredFileResult> UploadAsync(
        Stream content,
        string fileName,
        string mimeType,
        string folderPath,
        CancellationToken ct = default)
    {
        var safeFolder = folderPath.Replace("..", string.Empty).Trim('/', '\\');
        var targetDir = Path.Combine(_rootPath, safeFolder);
        Directory.CreateDirectory(targetDir);

        var fileId = $"{Guid.NewGuid():N}_{Path.GetFileName(fileName)}";
        var fullPath = Path.Combine(targetDir, fileId);

        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        await File.WriteAllBytesAsync(fullPath, bytes, ct);
        var relativeRoute = Path.Combine(safeFolder, fileId).Replace('\\', '/');

        return new StoredFileResult(fileId, relativeRoute, hash, bytes.LongLength);
    }

    public Task<Stream?> DownloadAsync(string driveFileId, CancellationToken ct = default)
    {
        var match = Directory.EnumerateFiles(_rootPath, driveFileId, SearchOption.AllDirectories).FirstOrDefault();
        if (match is null || !File.Exists(match))
            return Task.FromResult<Stream?>(null);

        Stream stream = File.OpenRead(match);
        return Task.FromResult<Stream?>(stream);
    }

    public async Task<FileIntegrityCheckResult> VerifyIntegrityAsync(string driveFileId, string expectedSha256, CancellationToken ct = default)
    {
        var match = Directory.EnumerateFiles(_rootPath, driveFileId, SearchOption.AllDirectories).FirstOrDefault();
        if (match is null || !File.Exists(match))
            return new FileIntegrityCheckResult("NO_ENCONTRADO", null);

        var bytes = await File.ReadAllBytesAsync(match, ct);
        var actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        return string.Equals(actualHash, expectedSha256, StringComparison.OrdinalIgnoreCase)
            ? new FileIntegrityCheckResult("OK", actualHash)
            : new FileIntegrityCheckResult("HASH_DISTINTO", actualHash);
    }
}

/// <summary>
/// Adaptador de Google Drive con Cuenta de Servicio (Decisión D7).
/// Requiere configurar FileStorage:GoogleDrive:ServiceAccountKeyPath y RootFolderId en el gestor de secretos.
/// </summary>
public sealed class GoogleDriveFileStorage(
    ILogger<GoogleDriveFileStorage> logger) : IFileStorage
{
    public string ProviderName => "GOOGLE_DRIVE";

    public Task<StoredFileResult> UploadAsync(Stream content, string fileName, string mimeType, string folderPath, CancellationToken ct = default)
    {
        logger.LogWarning("GoogleDriveFileStorage requiere credenciales de cuenta de servicio configuradas por OTI (P7).");
        throw new NotSupportedException("Configure las credenciales de cuenta de servicio de Google Drive o utilice FileStorage:Provider=LOCAL_DEV en desarrollo.");
    }

    public Task<Stream?> DownloadAsync(string driveFileId, CancellationToken ct = default)
        => throw new NotSupportedException("Configure las credenciales de cuenta de servicio de Google Drive (P7).");

    public Task<FileIntegrityCheckResult> VerifyIntegrityAsync(string driveFileId, string expectedSha256, CancellationToken ct = default)
        => throw new NotSupportedException("Configure las credenciales de cuenta de servicio de Google Drive (P7).");
}

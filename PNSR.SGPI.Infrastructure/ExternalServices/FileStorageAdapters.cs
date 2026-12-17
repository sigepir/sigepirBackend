using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Adaptador local de desarrollo para IFileStorage.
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
/// Adaptador productivo de Google Drive API v3 con Cuenta de Servicio (OAuth2 JWT RS256)
/// para almacenamiento oficial de evidencias de SIGEPIR (Seguimiento, Riesgos, Compromisos, Destrabe).
/// Soporta carpetas en Mi Unidad compartidas y Unidades Compartidas (Shared Drives).
/// </summary>
public sealed class GoogleDriveFileStorage(
    IHttpClientFactory httpClientFactory,
    IOptions<FileStorageOptions> storageOptions,
    TimeProvider timeProvider,
    ILogger<GoogleDriveFileStorage> logger) : IFileStorage
{
    private const string DriveScope = "https://www.googleapis.com/auth/drive";
    private const string DefaultTokenUri = "https://oauth2.googleapis.com/token";
    private const string DriveFilesEndpoint = "https://www.googleapis.com/drive/v3/files";
    private const string DriveUploadEndpoint = "https://www.googleapis.com/upload/drive/v3/files";

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private readonly SemaphoreSlim _folderLock = new(1, 1);
    private readonly ConcurrentDictionary<string, string> _folderIdCache = new(StringComparer.OrdinalIgnoreCase);

    private string? _cachedToken;
    private DateTimeOffset _tokenExpiresAtUtc = DateTimeOffset.MinValue;
    private ServiceAccountCredentials? _cachedCredentials;

    public string ProviderName => "GOOGLE_DRIVE";

    public async Task<StoredFileResult> UploadAsync(
        Stream content,
        string fileName,
        string mimeType,
        string folderPath,
        CancellationToken ct = default)
    {
        var cfg = storageOptions.Value.GoogleDrive;
        if (string.IsNullOrWhiteSpace(cfg.RootFolderId))
            throw new DomainRuleException("GOOGLE_DRIVE_NO_CONFIGURADO",
                "Falta configurar FileStorage:GoogleDrive:RootFolderId con el ID de la carpeta raíz compartida en Google Drive.");

        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        var safeName = Path.GetFileName(fileName);
        var combinedPath = CombineFolderPath(cfg.FolderPrefix, folderPath);
        var token = await GetAccessTokenAsync(ct);
        var targetFolderId = await EnsureFolderHierarchyAsync(token, cfg.RootFolderId.Trim(), combinedPath, cfg.SharedDriveId, ct);

        var boundary = $"sigepir_{Guid.NewGuid():N}";
        var metadataObj = new
        {
            name = safeName,
            parents = new[] { targetFolderId },
            appProperties = new Dictionary<string, string>
            {
                ["sistema"] = "SIGEPIR",
                ["sha256"] = sha256
            }
        };
        var metadataJson = JsonSerializer.Serialize(metadataObj);

        var client = httpClientFactory.CreateClient("GoogleDriveClient");
        HttpResponseMessage? resp = null;
        string respBody = string.Empty;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            using var multipartBody = BuildMultipartRelatedBody(boundary, metadataJson, bytes, mimeType);
            using var req = new HttpRequestMessage(
                HttpMethod.Post,
                $"{DriveUploadEndpoint}?uploadType=multipart&supportsAllDrives=true&fields=id,name,sha256Checksum,size")
            {
                Content = multipartBody
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                resp = await client.SendAsync(req, ct);
                respBody = await resp.Content.ReadAsStringAsync(ct);
                break;
            }
            catch (HttpRequestException ex) when (attempt == 1)
            {
                logger.LogWarning(ex, "Error transitorio al subir '{File}' a Google Drive (intento 1/2). Reintentando...", safeName);
                await Task.Delay(500, ct);
            }
        }

        if (resp is null)
            throw new DomainRuleException("GOOGLE_DRIVE_UPLOAD_ERROR", "No se obtuvo respuesta de Google Drive.");

        using (resp)
        {
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogError("Google Drive upload falló ({Status}): {Body}", (int)resp.StatusCode, respBody);
                throw new DomainRuleException("GOOGLE_DRIVE_UPLOAD_ERROR",
                    $"No se pudo cargar el archivo en Google Drive (HTTP {(int)resp.StatusCode}).");
            }
        }

        using var doc = JsonDocument.Parse(respBody);
        var driveFileId = doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        if (string.IsNullOrWhiteSpace(driveFileId))
            throw new DomainRuleException("GOOGLE_DRIVE_UPLOAD_ERROR", "Google Drive no devolvió un ID de archivo válido.");

        var fullRoute = $"{combinedPath.Trim('/')}/{safeName}";
        logger.LogInformation("Evidencia cargada en Google Drive: {Route} (DriveFileId={DriveFileId}, {Bytes} bytes)",
            fullRoute, driveFileId, bytes.LongLength);

        return new StoredFileResult(driveFileId, fullRoute, sha256, bytes.LongLength);
    }

    public async Task<Stream?> DownloadAsync(string driveFileId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(driveFileId))
            return null;

        var token = await GetAccessTokenAsync(ct);
        var client = httpClientFactory.CreateClient("GoogleDriveClient");
        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            $"{DriveFilesEndpoint}/{Uri.EscapeDataString(driveFileId)}?alt=media&supportsAllDrives=true");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            logger.LogError("Google Drive download falló ({Status}) para {FileId}: {Body}", (int)resp.StatusCode, driveFileId, err);
            throw new DomainRuleException("GOOGLE_DRIVE_DOWNLOAD_ERROR",
                $"No se pudo descargar el archivo desde Google Drive (HTTP {(int)resp.StatusCode}).");
        }

        var ms = new MemoryStream();
        await resp.Content.CopyToAsync(ms, ct);
        ms.Position = 0;
        return ms;
    }

    public async Task<FileIntegrityCheckResult> VerifyIntegrityAsync(string driveFileId, string expectedSha256, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(driveFileId))
            return new FileIntegrityCheckResult("NO_ENCONTRADO", null);

        var token = await GetAccessTokenAsync(ct);
        var client = httpClientFactory.CreateClient("GoogleDriveClient");
        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            $"{DriveFilesEndpoint}/{Uri.EscapeDataString(driveFileId)}?fields=id,trashed,sha256Checksum&supportsAllDrives=true");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await client.SendAsync(req, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return new FileIntegrityCheckResult("NO_ENCONTRADO", null);

        if (!resp.IsSuccessStatusCode)
            return new FileIntegrityCheckResult("ERROR_VERIFICACION", null);

        var json = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("trashed", out var trashed) && trashed.ValueKind == JsonValueKind.True)
            return new FileIntegrityCheckResult("NO_ENCONTRADO", null);

        string? actualHash = doc.RootElement.TryGetProperty("sha256Checksum", out var shaProp)
            ? shaProp.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(actualHash))
        {
            await using var stream = await DownloadAsync(driveFileId, ct);
            if (stream is null)
                return new FileIntegrityCheckResult("NO_ENCONTRADO", null);

            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms, ct);
            actualHash = Convert.ToHexString(SHA256.HashData(ms.ToArray())).ToLowerInvariant();
        }

        return string.Equals(actualHash, expectedSha256, StringComparison.OrdinalIgnoreCase)
            ? new FileIntegrityCheckResult("OK", actualHash)
            : new FileIntegrityCheckResult("HASH_DISTINTO", actualHash);
    }

    private async Task<string> EnsureFolderHierarchyAsync(
        string accessToken,
        string rootFolderId,
        string combinedPath,
        string? sharedDriveId,
        CancellationToken ct)
    {
        var segments = combinedPath
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s != "." && s != "..")
            .ToArray();

        var currentParentId = rootFolderId;
        var cumulativePath = rootFolderId;

        foreach (var segment in segments)
        {
            cumulativePath = $"{cumulativePath}/{segment}";
            if (_folderIdCache.TryGetValue(cumulativePath, out var cachedId))
            {
                currentParentId = cachedId;
                continue;
            }

            await _folderLock.WaitAsync(ct);
            try
            {
                if (_folderIdCache.TryGetValue(cumulativePath, out cachedId))
                {
                    currentParentId = cachedId;
                    continue;
                }

                var foundId = await FindSubfolderAsync(accessToken, currentParentId, segment, sharedDriveId, ct)
                    ?? await CreateSubfolderAsync(accessToken, currentParentId, segment, ct);

                _folderIdCache[cumulativePath] = foundId;
                currentParentId = foundId;
            }
            finally
            {
                _folderLock.Release();
            }
        }

        return currentParentId;
    }

    private async Task<string?> FindSubfolderAsync(
        string accessToken,
        string parentId,
        string folderName,
        string? sharedDriveId,
        CancellationToken ct)
    {
        var escapedName = folderName.Replace("\\", "\\\\").Replace("'", "\\'");
        var q = $"name = '{escapedName}' and '{parentId}' in parents and mimeType = 'application/vnd.google-apps.folder' and trashed = false";
        var url = $"{DriveFilesEndpoint}?q={Uri.EscapeDataString(q)}&fields=files(id)&pageSize=1&supportsAllDrives=true&includeItemsFromAllDrives=true";
        if (!string.IsNullOrWhiteSpace(sharedDriveId))
            url += $"&corpora=drive&driveId={Uri.EscapeDataString(sharedDriveId.Trim())}";

        var client = httpClientFactory.CreateClient("GoogleDriveClient");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return null;

        var body = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("files", out var files) && files.ValueKind == JsonValueKind.Array && files.GetArrayLength() > 0)
        {
            return files[0].TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        }

        return null;
    }

    private async Task<string> CreateSubfolderAsync(string accessToken, string parentId, string folderName, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            name = folderName,
            mimeType = "application/vnd.google-apps.folder",
            parents = new[] { parentId }
        });

        var client = httpClientFactory.CreateClient("GoogleDriveClient");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{DriveFilesEndpoint}?supportsAllDrives=true&fields=id")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogError("No se pudo crear subcarpeta '{Folder}' en Google Drive ({Status}): {Body}", folderName, (int)resp.StatusCode, body);
            throw new DomainRuleException("GOOGLE_DRIVE_FOLDER_ERROR",
                $"No se pudo crear la carpeta '{folderName}' en Google Drive (HTTP {(int)resp.StatusCode}).");
        }

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("id").GetString()
            ?? throw new DomainRuleException("GOOGLE_DRIVE_FOLDER_ERROR", "Google Drive no devolvió ID de carpeta.");
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(_cachedToken) && now < _tokenExpiresAtUtc.AddMinutes(-5))
            return _cachedToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            now = timeProvider.GetUtcNow();
            if (!string.IsNullOrWhiteSpace(_cachedToken) && now < _tokenExpiresAtUtc.AddMinutes(-5))
                return _cachedToken;

            var cfg = storageOptions.Value.GoogleDrive;
            var client = httpClientFactory.CreateClient("GoogleDriveClient");
            string tokenUri;
            Dictionary<string, string> formFields;

            if (!string.IsNullOrWhiteSpace(cfg.OAuthRefreshToken)
                && !string.IsNullOrWhiteSpace(cfg.OAuthClientId)
                && !string.IsNullOrWhiteSpace(cfg.OAuthClientSecret))
            {
                tokenUri = DefaultTokenUri;
                formFields = new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = cfg.OAuthClientId.Trim(),
                    ["client_secret"] = cfg.OAuthClientSecret.Trim(),
                    ["refresh_token"] = cfg.OAuthRefreshToken.Trim()
                };
            }
            else
            {
                var creds = LoadServiceAccountCredentials();
                var assertion = BuildSignedJwtAssertion(creds, now);
                tokenUri = creds.TokenUri;
                formFields = new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                    ["assertion"] = assertion
                };
            }

            using var form = new FormUrlEncodedContent(formFields);
            using var resp = await client.PostAsync(tokenUri, form, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogError("Error OAuth2 Google Drive ({Status}): {Body}", (int)resp.StatusCode, body);
                throw new DomainRuleException("GOOGLE_DRIVE_AUTH_ERROR",
                    $"No se pudo autenticar con Google Drive (HTTP {(int)resp.StatusCode}).");
            }

            using var doc = JsonDocument.Parse(body);
            var accessToken = doc.RootElement.GetProperty("access_token").GetString();
            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var exp) ? exp.GetInt32() : 3600;
            if (string.IsNullOrWhiteSpace(accessToken))
                throw new DomainRuleException("GOOGLE_DRIVE_AUTH_ERROR", "Google OAuth2 no devolvió access_token.");

            _cachedToken = accessToken;
            _tokenExpiresAtUtc = now.AddSeconds(Math.Max(60, expiresIn));
            return accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    internal ServiceAccountCredentials LoadServiceAccountCredentials()
    {
        if (_cachedCredentials is not null)
            return _cachedCredentials;

        var cfg = storageOptions.Value.GoogleDrive;
        string? rawJson = null;

        if (!string.IsNullOrWhiteSpace(cfg.ServiceAccountJsonBase64))
        {
            rawJson = Encoding.UTF8.GetString(Convert.FromBase64String(cfg.ServiceAccountJsonBase64.Trim()));
        }
        else
        {
            var path = !string.IsNullOrWhiteSpace(cfg.ServiceAccountJsonPath)
                ? cfg.ServiceAccountJsonPath.Trim()
                : Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");

            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                rawJson = File.ReadAllText(path, Encoding.UTF8);
        }

        if (string.IsNullOrWhiteSpace(rawJson))
            throw new DomainRuleException("GOOGLE_DRIVE_NO_CONFIGURADO",
                "Configure FileStorage:GoogleDrive:ServiceAccountJsonPath (o ServiceAccountJsonBase64 / GOOGLE_APPLICATION_CREDENTIALS) para almacenar evidencias en Google Drive, o use FileStorage:Provider=LOCAL_DEV en desarrollo.");

        using var doc = JsonDocument.Parse(rawJson);
        var root = doc.RootElement;
        var email = root.TryGetProperty("client_email", out var em) ? em.GetString() : null;
        var privateKey = root.TryGetProperty("private_key", out var pk) ? pk.GetString() : null;
        var tokenUri = root.TryGetProperty("token_uri", out var tu) && !string.IsNullOrWhiteSpace(tu.GetString())
            ? tu.GetString()!
            : DefaultTokenUri;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(privateKey))
            throw new DomainRuleException("GOOGLE_DRIVE_CREDENCIALES_INVALIDAS",
                "El JSON de Cuenta de Servicio de Google Drive debe incluir 'client_email' y 'private_key'.");

        _cachedCredentials = new ServiceAccountCredentials(email, privateKey, tokenUri);
        return _cachedCredentials;
    }

    internal static string BuildSignedJwtAssertion(ServiceAccountCredentials creds, DateTimeOffset nowUtc)
    {
        var iat = nowUtc.ToUnixTimeSeconds();
        var exp = iat + 3600;

        var headerJson = """{"alg":"RS256","typ":"JWT"}""";
        var payloadJson = JsonSerializer.Serialize(new
        {
            iss = creds.ClientEmail,
            scope = DriveScope,
            aud = creds.TokenUri,
            iat,
            exp
        });

        var signingInput = $"{Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson))}.{Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson))}";
        using var rsa = RSA.Create();
        rsa.ImportFromPem(creds.PrivateKeyPem);
        var signature = rsa.SignData(Encoding.UTF8.GetBytes(signingInput), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    private static ByteArrayContent BuildMultipartRelatedBody(string boundary, string metadataJson, byte[] fileBytes, string mimeType)
    {
        using var ms = new MemoryStream();
        var part1 = Encoding.UTF8.GetBytes(
            $"--{boundary}\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n{metadataJson}\r\n" +
            $"--{boundary}\r\nContent-Type: {mimeType}\r\n\r\n");
        var closing = Encoding.UTF8.GetBytes($"\r\n--{boundary}--\r\n");

        ms.Write(part1, 0, part1.Length);
        ms.Write(fileBytes, 0, fileBytes.Length);
        ms.Write(closing, 0, closing.Length);

        var content = new ByteArrayContent(ms.ToArray());
        content.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/related; boundary={boundary}");
        return content;
    }

    private static string CombineFolderPath(string? prefix, string folderPath)
    {
        var cleanPrefix = (prefix ?? string.Empty).Replace('\\', '/').Trim('/');
        var cleanFolder = (folderPath ?? string.Empty).Replace('\\', '/').Trim('/');
        if (string.IsNullOrEmpty(cleanPrefix)) return cleanFolder;
        if (string.IsNullOrEmpty(cleanFolder)) return cleanPrefix;
        return cleanFolder.StartsWith(cleanPrefix, StringComparison.OrdinalIgnoreCase)
            ? cleanFolder
            : $"{cleanPrefix}/{cleanFolder}";
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    internal sealed record ServiceAccountCredentials(string ClientEmail, string PrivateKeyPem, string TokenUri);
}

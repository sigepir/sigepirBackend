using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace PNSR.SGPI.Api.Logging;

/// <summary>
/// Configuración del logger diario rotativo en disco para ambientes IIS (QAS y Producción) y DEV.
/// </summary>
public sealed class FileLoggingOptions
{
    public const string SectionName = "FileLogging";

    /// <summary>Habilita o deshabilita la escritura de logs en archivo.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Carpeta de destino (relativa a ContentRootPath o absoluta, ej. "logs" o "C:\inetpub\logs\sigepir").</summary>
    public string Directory { get; set; } = "logs";

    /// <summary>Prefijo de archivo (genera {Prefix}-YYYY-MM-DD.log y {Prefix}-errors-YYYY-MM-DD.log).</summary>
    public string FilePrefix { get; set; } = "sigepir";

    /// <summary>Nivel mínimo global para el archivo principal (Information, Warning, Error, etc.).</summary>
    public LogLevel MinLevel { get; set; } = LogLevel.Information;

    /// <summary>Días de retención automática antes de depurar archivos .log antiguos.</summary>
    public int RetainDays { get; set; } = 30;

    /// <summary>Escribe además un archivo exclusivo de advertencias y errores ({Prefix}-errors-YYYY-MM-DD.log).</summary>
    public bool SeparateErrorLog { get; set; } = true;

    /// <summary>Tamaño máximo aproximado en MB por archivo diario para proteger el disco en IIS.</summary>
    public int MaxFileSizeMb { get; set; } = 50;

    /// <summary>Zona horaria para timestamps y corte diario (por defecto hora de Perú).</summary>
    public string TimeZoneId { get; set; } = "America/Lima";
}

/// <summary>
/// Proveedor de ILogger diario rotativo, no bloqueante (Channel acotado) y apto para IIS en QAS/Producción.
/// Incluye CorrelationId (traceId), hora local de Perú, archivo separado de errores y depuración por retención.
/// </summary>
public sealed class DailyRollingFileLoggerProvider : ILoggerProvider
{
    private readonly record struct LogItem(
        DateTimeOffset LocalTimestamp,
        LogLevel Level,
        string Category,
        string? CorrelationId,
        string Message,
        string? ExceptionText);

    private readonly FileLoggingOptions _options;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;
    private readonly string _baseDirectory;
    private readonly long _maxBytesPerFile;
    private readonly ConcurrentDictionary<string, DailyRollingFileLogger> _loggers = new(StringComparer.Ordinal);
    private readonly Channel<LogItem> _channel;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _writerTask;
    private DateOnly _lastPurgeDate = DateOnly.MinValue;
    private int _disposed;

    public DailyRollingFileLoggerProvider(
        IOptions<FileLoggingOptions> options,
        IHostEnvironment hostEnvironment,
        IHttpContextAccessor? httpContextAccessor = null,
        TimeProvider? timeProvider = null)
        : this(options.Value, hostEnvironment.ContentRootPath, httpContextAccessor, timeProvider)
    {
    }

    internal DailyRollingFileLoggerProvider(
        FileLoggingOptions options,
        string contentRootPath,
        IHttpContextAccessor? httpContextAccessor = null,
        TimeProvider? timeProvider = null)
    {
        _options = options ?? new FileLoggingOptions();
        _httpContextAccessor = httpContextAccessor;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _timeZone = ResolveTimeZone(_options.TimeZoneId);
        _maxBytesPerFile = Math.Clamp(_options.MaxFileSizeMb, 1, 500) * 1024L * 1024L;

        var rawDir = string.IsNullOrWhiteSpace(_options.Directory) ? "logs" : _options.Directory.Trim();
        _baseDirectory = Path.IsPathRooted(rawDir)
            ? rawDir
            : Path.GetFullPath(Path.Combine(contentRootPath, rawDir));

        _channel = Channel.CreateBounded<LogItem>(new BoundedChannelOptions(10_000)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropOldest
        });

        if (_options.Enabled)
        {
            TryEnsureDirectory(_baseDirectory);
            _writerTask = Task.Run(ProcessQueueAsync);
        }
        else
        {
            _writerTask = Task.CompletedTask;
        }
    }

    public ILogger CreateLogger(string categoryName)
        => _loggers.GetOrAdd(categoryName, name => new DailyRollingFileLogger(this, name));

    internal bool IsEnabled(string categoryName, LogLevel logLevel)
    {
        if (!_options.Enabled || logLevel == LogLevel.None || Volatile.Read(ref _disposed) == 1)
            return false;

        if (logLevel < _options.MinLevel)
            return false;

        // Reducir ruido de infraestructura ASP.NET/EF Core en disco (solo Warning+ para Microsoft.*/System.*)
        if (logLevel < LogLevel.Warning
            && (categoryName.StartsWith("Microsoft.", StringComparison.Ordinal)
                || categoryName.StartsWith("System.", StringComparison.Ordinal)))
        {
            return false;
        }

        return true;
    }

    internal void Enqueue(string categoryName, LogLevel logLevel, string message, Exception? exception)
    {
        if (!IsEnabled(categoryName, logLevel)) return;

        var localNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone);
        string? corrId = null;
        var httpCtx = _httpContextAccessor?.HttpContext;
        if (httpCtx is not null)
        {
            corrId = httpCtx.Items.TryGetValue("CorrelationId", out var cid) && cid is not null
                ? cid.ToString()
                : httpCtx.TraceIdentifier;
        }
        else
        {
            corrId = Activity.Current?.Id;
        }

        _channel.Writer.TryWrite(new LogItem(
            localNow,
            logLevel,
            categoryName,
            corrId,
            message,
            exception?.ToString()));
    }

    private async Task ProcessQueueAsync()
    {
        var sb = new StringBuilder(512);
        try
        {
            while (await _channel.Reader.WaitToReadAsync(_cts.Token).ConfigureAwait(false))
            {
                while (_channel.Reader.TryRead(out var item))
                {
                    WriteItem(item, sb);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Drenar remanente al cerrar la aplicación
            while (_channel.Reader.TryRead(out var item))
            {
                WriteItem(item, sb);
            }
        }
        catch
        {
            // Nunca tumbar el proceso IIS por un fallo de disco en logging
        }
    }

    private void WriteItem(in LogItem item, StringBuilder sb)
    {
        try
        {
            var today = DateOnly.FromDateTime(item.LocalTimestamp.DateTime);
            if (today != _lastPurgeDate)
            {
                _lastPurgeDate = today;
                TryEnsureDirectory(_baseDirectory);
                PurgeOldFiles(today);
            }

            sb.Clear();
            sb.Append(item.LocalTimestamp.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture));
            sb.Append(" [").Append(ShortLevel(item.Level)).Append(']');
            if (!string.IsNullOrWhiteSpace(item.CorrelationId))
                sb.Append(" [corr:").Append(item.CorrelationId).Append(']');
            sb.Append(" [").Append(item.Category).Append("] ");
            sb.AppendLine(item.Message);
            if (!string.IsNullOrWhiteSpace(item.ExceptionText))
                sb.AppendLine(item.ExceptionText);

            var line = sb.ToString();
            var prefix = string.IsNullOrWhiteSpace(_options.FilePrefix) ? "sigepir" : _options.FilePrefix.Trim();
            var dateStamp = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var mainPath = Path.Combine(_baseDirectory, $"{prefix}-{dateStamp}.log");
            AppendWithSizeGuard(mainPath, line);

            if (_options.SeparateErrorLog && item.Level >= LogLevel.Warning)
            {
                var errPath = Path.Combine(_baseDirectory, $"{prefix}-errors-{dateStamp}.log");
                AppendWithSizeGuard(errPath, line);
            }
        }
        catch
        {
            // Aislamiento ante errores de E/S en disco
        }
    }

    private void AppendWithSizeGuard(string filePath, string content)
    {
        if (File.Exists(filePath) && new FileInfo(filePath).Length >= _maxBytesPerFile)
            return;

        File.AppendAllText(filePath, content, Encoding.UTF8);
    }

    internal void PurgeOldFiles(DateOnly referenceDate)
    {
        var retainDays = Math.Clamp(_options.RetainDays, 1, 365);
        var cutoff = referenceDate.AddDays(-retainDays);
        var prefix = string.IsNullOrWhiteSpace(_options.FilePrefix) ? "sigepir" : _options.FilePrefix.Trim();

        try
        {
            if (!Directory.Exists(_baseDirectory)) return;
            foreach (var file in Directory.EnumerateFiles(_baseDirectory, $"{prefix}-*.log"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (name.Length < 10) continue;
                var datePart = name[^10..];
                if (DateOnly.TryParseExact(datePart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fileDate)
                    && fileDate < cutoff)
                {
                    try { File.Delete(file); } catch { /* ignorar archivo bloqueado */ }
                }
            }
        }
        catch
        {
            // Ignorar fallos de limpieza
        }
    }

    private static string ShortLevel(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "INF"
    };

    private static void TryEnsureDirectory(string path)
    {
        try { Directory.CreateDirectory(path); } catch { /* ignorar */ }
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim()); } catch { }
        }
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); } catch { }
        try { return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"); } catch { }
        return TimeZoneInfo.CreateCustomTimeZone("Peru", TimeSpan.FromHours(-5), "Peru", "Peru");
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
        _channel.Writer.TryComplete();
        try { _writerTask.Wait(TimeSpan.FromSeconds(3)); } catch { }
        _cts.Cancel();
        _cts.Dispose();
    }

    private sealed class DailyRollingFileLogger(DailyRollingFileLoggerProvider provider, string categoryName) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(categoryName, logLevel);

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var message = formatter(state, exception);
            if (string.IsNullOrWhiteSpace(message) && exception is null) return;
            provider.Enqueue(categoryName, logLevel, message, exception);
        }
    }
}

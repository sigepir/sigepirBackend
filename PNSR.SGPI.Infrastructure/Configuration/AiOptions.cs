namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Configuración tipada para Lectura Inteligente de Proyectos (sección "AiSettings").
/// Soporta:
/// - "GEMINI": Google Gemini API (recomendado: gemini-2.5-flash).
/// - "OPENAI": OpenAI / Azure OpenAI compatible (/v1/chat/completions).
/// - "RULES": Motor determinístico local sin llamadas externas.
/// Si ApiKey está vacía, hace fallback automático y silencioso al motor de reglas de SIGEPIR.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "AiSettings";

    public string Provider { get; set; } = "GEMINI";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-flash-lite-latest";
    public string? BaseUrl { get; set; }
    public int CacheMinutes { get; set; } = 60;
    public int TimeoutSeconds { get; set; } = 25;
}

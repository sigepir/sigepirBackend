using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Cliente LLM desacoplado (Google Gemini / OpenAI compatible) para generar
/// la Lectura Ejecutiva de Proyectos de Inversión en SIGEPIR (PNSR / MVCS).
/// Si no hay ApiKey configurada o el proveedor responde con error, devuelve null para que
/// el servicio haga fallback transparente al motor determinístico de reglas.
/// </summary>
public sealed class AiProjectAdvisorClient(
    IHttpClientFactory httpClientFactory,
    IOptions<AiOptions> aiOptions,
    TimeProvider timeProvider,
    ILogger<AiProjectAdvisorClient> logger) : IAiProjectAdvisorClient
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(aiOptions.Value.ApiKey)
        && !aiOptions.Value.ApiKey.Contains("CONFIGURAR", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(aiOptions.Value.Provider, "RULES", StringComparison.OrdinalIgnoreCase);

    public string ProviderName => (aiOptions.Value.Provider ?? "GEMINI").Trim().ToUpperInvariant();

    public string ModelName => string.IsNullOrWhiteSpace(aiOptions.Value.Model)
        ? "gemini-flash-lite-latest"
        : aiOptions.Value.Model.Trim();

    public async Task<AiGeneratedReading?> GenerateProjectReadingAsync(AiProjectContext ctx, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return null;

        try
        {
            var prompt = BuildPrompt(ctx);
            var rawJson = ProviderName == "OPENAI"
                ? await CallOpenAiAsync(prompt, ct)
                : await CallGeminiAsync(prompt, ct);

            if (string.IsNullOrWhiteSpace(rawJson))
                return null;

            return ParseStructuredReading(rawJson, ProviderName, ModelName, timeProvider.GetUtcNow());
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AiProjectAdvisorClient ({Provider}/{Model}) falló para CUI {Cui}; usando fallback de reglas.",
                ProviderName, ModelName, ctx.Cui);
            return null;
        }
    }

    private async Task<string?> CallGeminiAsync(string prompt, CancellationToken ct)
    {
        var cfg = aiOptions.Value;
        var baseUrl = string.IsNullOrWhiteSpace(cfg.BaseUrl)
            ? "https://generativelanguage.googleapis.com/v1beta"
            : cfg.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/models/{Uri.EscapeDataString(ModelName)}:generateContent?key={Uri.EscapeDataString(cfg.ApiKey.Trim())}";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.25,
                maxOutputTokens = 700,
                responseMimeType = "application/json"
            }
        };

        var client = httpClientFactory.CreateClient("AiAdvisorClient");
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogWarning("Gemini API respondió HTTP {Status}: {Body}", (int)resp.StatusCode, body.Length > 300 ? body[..300] : body);
            return null;
        }

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("candidates", out var candidates)
            && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0
            && candidates[0].TryGetProperty("content", out var content)
            && content.TryGetProperty("parts", out var parts)
            && parts.ValueKind == JsonValueKind.Array && parts.GetArrayLength() > 0
            && parts[0].TryGetProperty("text", out var textProp))
        {
            return textProp.GetString();
        }

        return null;
    }

    private async Task<string?> CallOpenAiAsync(string prompt, CancellationToken ct)
    {
        var cfg = aiOptions.Value;
        var baseUrl = string.IsNullOrWhiteSpace(cfg.BaseUrl)
            ? "https://api.openai.com/v1"
            : cfg.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/chat/completions";

        var payload = new
        {
            model = ModelName,
            temperature = 0.25,
            response_format = new { type = "json_object" },
            messages = new[]
            {
                new { role = "system", content = "Eres un asesor senior de inversión pública del PNSR (MVCS Perú). Responde SOLO en JSON válido." },
                new { role = "user", content = prompt }
            }
        };

        var client = httpClientFactory.CreateClient("AiAdvisorClient");
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.ApiKey.Trim());

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogWarning("OpenAI API respondió HTTP {Status}: {Body}", (int)resp.StatusCode, body.Length > 300 ? body[..300] : body);
            return null;
        }

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("choices", out var choices)
            && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0
            && choices[0].TryGetProperty("message", out var msg)
            && msg.TryGetProperty("content", out var content))
        {
            return content.GetString();
        }

        return null;
    }

    private static string BuildPrompt(AiProjectContext c)
    {
        var ejecPct = c.Pim > 0 ? Math.Round(c.Devengado / c.Pim * 100m, 1) : 0m;
        var hitosTxt = c.HitosVencidos.Count > 0 ? string.Join("; ", c.HitosVencidos.Take(4)) : "Ninguno";
        var riesgosTxt = c.RiesgosActivos.Count > 0 ? string.Join("; ", c.RiesgosActivos.Take(5)) : "Sin riesgos activos registrados";

        return $$"""
            Actúa como especialista senior en gestión de proyectos de saneamiento rural del PNSR (Ministerio de Vivienda, Construcción y Saneamiento del Perú).
            Redacta una lectura ejecutiva concisa y accionable (en español de Perú, tono institucional, sin inventar cifras) usando exclusivamente estos datos al corte {{c.FechaCorte:dd/MM/yyyy}}:

            - CUI: {{c.Cui}} | Proyecto: {{c.Nombre}}
            - Unidad: {{c.UnidadOrganica}} | Etapa: {{c.Etapa}} | Estado: {{c.Estado}} | Ubicación: {{c.Ubicacion}}
            - Presupuesto: PIM S/ {{c.Pim:N2}}, Devengado S/ {{c.Devengado:N2}} ({{ejecPct}}%), Proyección cierre anual: {{c.DevengadoProyectadoPct:N1}}%
            - Avance físico: Real {{(c.AvanceFisicoReal?.ToString("0.0") ?? "N/A")}}% vs Programado {{(c.AvanceFisicoProg?.ToString("0.0") ?? "N/A")}}% | Ritmo semanal: {{(c.RitmoSemanal?.ToString("0.00") ?? "N/A")}}%/sem
            - Declaración ¿Culmina este año?: {{c.CulminaAnio}} | Proyección llega a meta física: {{(c.LlegaMetaAnio ? "Sí" : "No")}}
            - Hitos vencidos: {{hitosTxt}}
            - Riesgos activos: {{riesgosTxt}}
            - Estado situacional SSP: {{(string.IsNullOrWhiteSpace(c.EstadoSituacionalSsp) ? "No registrado" : c.EstadoSituacionalSsp)}}
            - Último seguimiento semanal: {{(string.IsNullOrWhiteSpace(c.UltimoSeguimiento) ? "Sin registro reciente" : c.UltimoSeguimiento)}}

            Devuelve ÚNICAMENTE un JSON válido con esta estructura exacta:
            {
              "resumen": "Un párrafo claro de máximo 3 oraciones con diagnóstico integral (avance físico, ejecución financiera, riesgos/hitos).",
              "acciones": [
                "Acción concreta 1 priorizada para el coordinador o especialista",
                "Acción concreta 2",
                "Acción concreta 3"
              ]
            }
            """;
    }

    internal static AiGeneratedReading? ParseStructuredReading(string rawText, string provider, string model, DateTimeOffset nowUtc)
    {
        var clean = rawText.Trim();
        if (clean.StartsWith("```", StringComparison.Ordinal))
        {
            var firstBrace = clean.IndexOf('{');
            var lastBrace = clean.LastIndexOf('}');
            if (firstBrace >= 0 && lastBrace > firstBrace)
                clean = clean[firstBrace..(lastBrace + 1)];
        }

        using var doc = JsonDocument.Parse(clean);
        var root = doc.RootElement;
        var resumen = root.TryGetProperty("resumen", out var r) ? r.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(resumen)) return null;

        var acciones = new List<string>();
        if (root.TryGetProperty("acciones", out var acc) && acc.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in acc.EnumerateArray())
            {
                var txt = item.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(txt))
                    acciones.Add(txt);
            }
        }

        return new AiGeneratedReading(resumen, acciones, $"IA_{provider}", model, nowUtc);
    }
}

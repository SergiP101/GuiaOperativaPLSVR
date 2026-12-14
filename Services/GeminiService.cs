using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GuiaOperativaPLSVR.Models;

namespace GuiaOperativaPLSVR.Services;

public class GeminiService
{
    private readonly HttpClient _http;

    public GeminiService(HttpClient http) => _http = http;

    public async Task<Protocolo> GenerarProtocoloAsync(
        AdminConfig config,
        string titulo,
        string categoria,
        string normativa,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(config.GeminiApiKey))
            throw new InvalidOperationException("Falta la API Key de Gemini en la configuración local.");

        var modelo = string.IsNullOrWhiteSpace(config.GeminiModel)
            ? "gemini-2.5-flash"
            : config.GeminiModel.Trim();

        var url =
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelo)}:generateContent?key={Uri.EscapeDataString(config.GeminiApiKey.Trim())}";

        var prompt = ConstruirPrompt(titulo, categoria, normativa);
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
                temperature = 0.2,
                responseMimeType = "application/json"
            }
        };

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Gemini HTTP {(int)response.StatusCode}: {Truncar(body, 800)}");

        var texto = ExtraerTexto(body);
        var json = ExtraerJson(texto);
        var protocolo = ProtocolosService.DeserializarProtocolo(json)
            ?? throw new InvalidOperationException("Gemini no devolvió un Protocolo válido.");

        if (string.IsNullOrWhiteSpace(protocolo.Titulo))
            protocolo.Titulo = titulo;
        if (string.IsNullOrWhiteSpace(protocolo.Categoria))
            protocolo.Categoria = categoria;
        if (string.IsNullOrWhiteSpace(protocolo.Id))
            protocolo.Id = Guid.NewGuid().ToString("N")[..12];
        if (string.IsNullOrWhiteSpace(protocolo.NodoInicial) && protocolo.Nodos.Count > 0)
            protocolo.NodoInicial = protocolo.Nodos[0].Id;

        return protocolo;
    }

    private static string ConstruirPrompt(string titulo, string categoria, string normativa)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres un asistente jurídico-operativo para la Policía Local de San Vicente del Raspeig (Alicante, España).");
        sb.AppendLine("Debes convertir la normativa pegada en UN ÚNICO objeto JSON válido, sin markdown, sin comentarios y sin texto alrededor.");
        sb.AppendLine("El JSON debe coincidir EXACTAMENTE con este esquema:");
        sb.AppendLine("""
{
  "id": "slug-corto-en-kebab-case",
  "titulo": "string",
  "categoria": "string",
  "palabrasClave": ["string"],
  "articulos": ["string"],
  "nodoInicial": "id-del-primer-nodo",
  "nodos": [
    {
      "id": "n1",
      "tipo": "pregunta",
      "pregunta": "pregunta operativa binaria",
      "referenciaNormativa": "Ley, artículo y apartado exactos",
      "si": "id-nodo-si",
      "no": "id-nodo-no",
      "actuacion": null,
      "baseLegal": null,
      "documentacion": null
    },
    {
      "id": "r1",
      "tipo": "resolucion",
      "pregunta": null,
      "referenciaNormativa": "artículo que cierra la actuación",
      "si": null,
      "no": null,
      "actuacion": "procedimiento a seguir",
      "baseLegal": "base legal completa",
      "documentacion": "diligencias y documentos a instruir"
    }
  ]
}
""");
        sb.AppendLine("Reglas estrictas:");
        sb.AppendLine("- Todas las decisiones son binarias (campos si / no apuntan a id de otros nodos).");
        sb.AppendLine("- Mínimo 4 niveles de profundidad de preguntas antes de llegar a resoluciones en las ramas principales.");
        sb.AppendLine("- Cada pregunta debe citar el artículo, apartado u ordenanza exactos extraídos del texto.");
        sb.AppendLine("- tipo solo puede ser \"pregunta\" o \"resolucion\".");
        sb.AppendLine("- No inventes artículos que no estén en el texto; si falta detalle, indícalo en referenciaNormativa como interpretación operativa del precepto citado.");
        sb.AppendLine("- Redacta en castellano, estilo de guía operativa policial, frases cortas y claras para uso en vía pública.");
        sb.AppendLine($"Título solicitado: {titulo}");
        sb.AppendLine($"Categoría: {categoria}");
        sb.AppendLine("NORMATIVA A ESTRUCTURAR:");
        sb.AppendLine(normativa);
        return sb.ToString();
    }

    private static string ExtraerTexto(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("candidates", out var candidates)
            && candidates.GetArrayLength() > 0)
        {
            var parts = candidates[0].GetProperty("content").GetProperty("parts");
            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var text))
                    sb.Append(text.GetString());
            }
            return sb.ToString();
        }

        throw new InvalidOperationException("Respuesta de Gemini sin candidates/text.");
    }

    private static string ExtraerJson(string texto)
    {
        var t = texto.Trim();
        if (t.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNl = t.IndexOf('\n');
            t = firstNl >= 0 ? t[(firstNl + 1)..] : t;
            var fence = t.LastIndexOf("```", StringComparison.Ordinal);
            if (fence >= 0)
                t = t[..fence];
            t = t.Trim();
        }

        var start = t.IndexOf('{');
        var end = t.LastIndexOf('}');
        if (start >= 0 && end > start)
            return t[start..(end + 1)];

        throw new InvalidOperationException("No se encontró un objeto JSON en la respuesta de Gemini.");
    }

    private static string Truncar(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}

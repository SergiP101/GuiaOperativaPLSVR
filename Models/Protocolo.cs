using System.Text.Json.Serialization;

namespace GuiaOperativaPLSVR.Models;

public class CatalogoProtocolos
{
    [JsonPropertyName("protocolos")]
    public List<Protocolo> Protocolos { get; set; } = [];
}

public class Protocolo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];

    [JsonPropertyName("titulo")]
    public string Titulo { get; set; } = "";

    [JsonPropertyName("categoria")]
    public string Categoria { get; set; } = "";

    [JsonPropertyName("palabrasClave")]
    public List<string> PalabrasClave { get; set; } = [];

    [JsonPropertyName("articulos")]
    public List<string> Articulos { get; set; } = [];

    [JsonPropertyName("nodoInicial")]
    public string NodoInicial { get; set; } = "";

    [JsonPropertyName("nodos")]
    public List<NodoDecision> Nodos { get; set; } = [];

    public NodoDecision? ObtenerNodo(string? id) =>
        Nodos.FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase));
}

public class NodoDecision
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    /// <summary>pregunta | resolucion</summary>
    [JsonPropertyName("tipo")]
    public string Tipo { get; set; } = "pregunta";

    [JsonPropertyName("pregunta")]
    public string? Pregunta { get; set; }

    [JsonPropertyName("referenciaNormativa")]
    public string? ReferenciaNormativa { get; set; }

    [JsonPropertyName("si")]
    public string? Si { get; set; }

    [JsonPropertyName("no")]
    public string? No { get; set; }

    [JsonPropertyName("actuacion")]
    public string? Actuacion { get; set; }

    [JsonPropertyName("baseLegal")]
    public string? BaseLegal { get; set; }

    [JsonPropertyName("documentacion")]
    public string? Documentacion { get; set; }

    [JsonIgnore]
    public bool EsResolucion =>
        string.Equals(Tipo, "resolucion", StringComparison.OrdinalIgnoreCase);
}

public class PasoHistorial
{
    public string NodoId { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public string? Decision { get; set; }
}

public class AdminConfig
{
    public string GeminiApiKey { get; set; } = "";
    public string GeminiModel { get; set; } = "gemini-2.5-flash";
    public string GitHubToken { get; set; } = "";
    public string GitHubUser { get; set; } = "";
    public string GitHubRepo { get; set; } = "";
    public string GitHubBranch { get; set; } = "main";

    public bool TieneCredencialesGemini => !string.IsNullOrWhiteSpace(GeminiApiKey);
    public bool TieneCredencialesGitHub =>
        !string.IsNullOrWhiteSpace(GitHubToken)
        && !string.IsNullOrWhiteSpace(GitHubUser)
        && !string.IsNullOrWhiteSpace(GitHubRepo);
}

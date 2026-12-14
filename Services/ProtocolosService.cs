using System.Net.Http.Json;
using System.Text.Json;
using GuiaOperativaPLSVR.Models;

namespace GuiaOperativaPLSVR.Services;

public class ProtocolosService
{
    public const string RutaRelativa = "data/protocolos.json";
    public const string RutaGitHub = "wwwroot/data/protocolos.json";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly HttpClient _http;
    private CatalogoProtocolos _catalogo = new();
    private bool _cargado;

    public ProtocolosService(HttpClient http) => _http = http;

    public IReadOnlyList<Protocolo> Protocolos => _catalogo.Protocolos;

    public async Task CargarAsync(bool forzar = false)
    {
        if (_cargado && !forzar) return;

        var catalogo = await _http.GetFromJsonAsync<CatalogoProtocolos>(RutaRelativa, JsonOpts);
        _catalogo = catalogo ?? new CatalogoProtocolos();
        _cargado = true;
    }

    public Protocolo? PorId(string? id) =>
        _catalogo.Protocolos.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<Protocolo> Buscar(string? texto)
    {
        var q = (texto ?? "").Trim();
        if (q.Length == 0)
            return _catalogo.Protocolos;

        return _catalogo.Protocolos.Where(p => Coincide(p, q));
    }

    public static bool Coincide(Protocolo p, string q)
    {
        return Contiene(p.Titulo, q)
            || Contiene(p.Categoria, q)
            || p.PalabrasClave.Any(k => Contiene(k, q))
            || p.Articulos.Any(a => Contiene(a, q))
            || p.Nodos.Any(n =>
                Contiene(n.Pregunta, q)
                || Contiene(n.ReferenciaNormativa, q)
                || Contiene(n.BaseLegal, q));
    }

    private static bool Contiene(string? valor, string q) =>
        !string.IsNullOrEmpty(valor) && valor.Contains(q, StringComparison.OrdinalIgnoreCase);

    public void ReemplazarCatalogo(CatalogoProtocolos catalogo)
    {
        _catalogo = catalogo;
        _cargado = true;
    }

    public void Upsert(Protocolo protocolo)
    {
        var idx = _catalogo.Protocolos.FindIndex(p =>
            string.Equals(p.Id, protocolo.Id, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            _catalogo.Protocolos[idx] = protocolo;
        else
            _catalogo.Protocolos.Add(protocolo);
    }

    public void Eliminar(string id) =>
        _catalogo.Protocolos.RemoveAll(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    public string SerializarCatalogo() => JsonSerializer.Serialize(_catalogo, JsonOpts);

    public static CatalogoProtocolos? DeserializarCatalogo(string json) =>
        JsonSerializer.Deserialize<CatalogoProtocolos>(json, JsonOpts);

    public static Protocolo? DeserializarProtocolo(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("protocolos", out var arr)
            && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0)
        {
            return JsonSerializer.Deserialize<Protocolo>(arr[0].GetRawText(), JsonOpts);
        }

        return JsonSerializer.Deserialize<Protocolo>(json, JsonOpts);
    }
}

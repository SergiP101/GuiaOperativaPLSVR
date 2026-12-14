using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GuiaOperativaPLSVR.Models;

namespace GuiaOperativaPLSVR.Services;

public class GitHubPublishService
{
    private readonly HttpClient _http;

    public GitHubPublishService(HttpClient http) => _http = http;

    public async Task PublicarCatalogoAsync(AdminConfig config, string jsonCatalogo, string mensajeCommit)
    {
        if (!config.TieneCredencialesGitHub)
            throw new InvalidOperationException("Faltan usuario, repositorio o token de GitHub en la configuración local.");

        var owner = config.GitHubUser.Trim();
        var repo = config.GitHubRepo.Trim();
        var branch = string.IsNullOrWhiteSpace(config.GitHubBranch) ? "main" : config.GitHubBranch.Trim();
        var path = ProtocolosService.RutaGitHub;
        var api = $"https://api.github.com/repos/{owner}/{repo}/contents/{path}";

        using var reqGet = new HttpRequestMessage(HttpMethod.Get, $"{api}?ref={Uri.EscapeDataString(branch)}");
        AplicarCabeceras(reqGet, config.GitHubToken);
        using var resGet = await _http.SendAsync(reqGet);
        var getBody = await resGet.Content.ReadAsStringAsync();
        string? sha = null;
        if (resGet.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            sha = null;
        }
        else if (!resGet.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"GitHub GET {(int)resGet.StatusCode}: {getBody}");
        }
        else
        {
            using var doc = JsonDocument.Parse(getBody);
            if (doc.RootElement.TryGetProperty("sha", out var shaEl))
                sha = shaEl.GetString();
        }

        var contentB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(jsonCatalogo));
        var payload = new Dictionary<string, object?>
        {
            ["message"] = mensajeCommit,
            ["content"] = contentB64,
            ["branch"] = branch,
        };
        if (!string.IsNullOrWhiteSpace(sha))
            payload["sha"] = sha;

        using var reqPut = new HttpRequestMessage(HttpMethod.Put, api)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        AplicarCabeceras(reqPut, config.GitHubToken);
        using var resPut = await _http.SendAsync(reqPut);
        var putBody = await resPut.Content.ReadAsStringAsync();
        if (!resPut.IsSuccessStatusCode)
            throw new InvalidOperationException($"GitHub PUT {(int)resPut.StatusCode}: {putBody}");
    }

    private static void AplicarCabeceras(HttpRequestMessage req, string token)
    {
        req.Headers.UserAgent.ParseAdd("GuiaOperativaPLSVR");
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        req.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
    }
}

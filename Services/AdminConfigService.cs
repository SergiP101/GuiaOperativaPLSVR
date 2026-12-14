using System.Text.Json;
using GuiaOperativaPLSVR.Models;
using Microsoft.JSInterop;

namespace GuiaOperativaPLSVR.Services;

public class AdminConfigService
{
    public const string StorageKey = "plsvr.admin.config";
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IJSRuntime _js;
    public AdminConfig Config { get; private set; } = new();

    public AdminConfigService(IJSRuntime js) => _js = js;

    public async Task CargarAsync()
    {
        var raw = await _js.InvokeAsync<string?>("plsvrStorage.get", StorageKey);
        if (string.IsNullOrWhiteSpace(raw))
        {
            Config = new AdminConfig();
            return;
        }

        try
        {
            Config = JsonSerializer.Deserialize<AdminConfig>(raw, JsonOpts) ?? new AdminConfig();
        }
        catch (JsonException)
        {
            Config = new AdminConfig();
        }
    }

    public async Task GuardarAsync(AdminConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.GitHubBranch))
            config.GitHubBranch = "main";
        if (string.IsNullOrWhiteSpace(config.GeminiModel))
            config.GeminiModel = "gemini-2.5-flash";

        Config = config;
        var json = JsonSerializer.Serialize(config, JsonOpts);
        await _js.InvokeVoidAsync("plsvrStorage.set", StorageKey, json);
    }
}

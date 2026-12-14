using Microsoft.JSInterop;

namespace GuiaOperativaPLSVR.Services;

public class ThemeService
{
    public const string StorageKey = "plsvr.theme";
    private readonly IJSRuntime _js;
    private bool _oscuro = true;

    public ThemeService(IJSRuntime js) => _js = js;

    public bool EsOscuro => _oscuro;
    public event Action? Changed;

    public async Task InicializarAsync()
    {
        var saved = await _js.InvokeAsync<string?>("plsvrStorage.get", StorageKey);
        _oscuro = !string.Equals(saved, "light", StringComparison.OrdinalIgnoreCase);
        await AplicarAsync();
    }

    public async Task AlternarAsync()
    {
        _oscuro = !_oscuro;
        await _js.InvokeVoidAsync("plsvrStorage.set", StorageKey, _oscuro ? "dark" : "light");
        await AplicarAsync();
        Changed?.Invoke();
    }

    private Task AplicarAsync() =>
        _js.InvokeVoidAsync("plsvrTheme.set", _oscuro ? "dark" : "light").AsTask();
}

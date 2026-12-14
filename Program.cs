using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using GuiaOperativaPLSVR;
using GuiaOperativaPLSVR.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<ProtocolosService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<AdminConfigService>();
builder.Services.AddScoped<GeminiService>();
builder.Services.AddScoped<GitHubPublishService>();

await builder.Build().RunAsync();

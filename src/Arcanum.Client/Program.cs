using Arcanum.Client;
using Arcanum.Client.Storage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<ServerStorage>();
builder.Services.AddScoped<ActiveCharacterMemory>();
builder.Services.AddScoped<DraftMemory>();
builder.Services.AddScoped<CharacterState>();

await builder.Build().RunAsync();

using System.Text.Json.Serialization;
using Arcanum.Domain;
using Arcanum.Server.Characters;
using Arcanum.Server.Data;
using Arcanum.Server.Spells;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Путь к базе читается при создании подключения, а не заранее, иначе тесты не смогут подставить свой файл.
// Относительный путь считается от ContentRootPath.
builder.Services.AddDbContext<AppDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var databasePath = Path.Combine(environment.ContentRootPath,
        configuration["Database:Path"] ?? "App_Data/arcanum.db");
    Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
    options.UseSqlite($"Data Source={databasePath}");
});

builder.Services.AddScoped<SpellRepository>();
builder.Services.AddScoped<CharacterRepository>();

// Перечисления в JSON строками, как и в базе: клиенту не нужна таблица номеров.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

var app = builder.Build();

// Миграции и справочник SRD применяются при запуске: отдельного шага развёртывания нет.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SrdImport.ImportIfEmpty(db);

    // Через репозиторий, а не db.Characters.Add: иначе не заполнится Position у ресурсов и особенностей.
    if (app.Environment.IsDevelopment() && !db.Characters.Any())
    {
        var characters = scope.ServiceProvider.GetRequiredService<CharacterRepository>();
        foreach (var character in DemoCharacters.All(DateTime.UtcNow))
        {
            await characters.SaveAsync(character);
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.MapOpenApi();                   // /openapi/v1.json
    app.MapScalarApiReference();        // /scalar
}

app.MapStaticAssets();

app.MapSpellEndpoints();
app.MapCharacterEndpoints();

// Без этого неизвестный адрес /api уходил бы в fallback клиента и получал index.html с кодом 200.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

// Нужен тестам API: WebApplicationFactory запускает сервер по этому классу.
public partial class Program;

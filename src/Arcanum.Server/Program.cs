using System.Text.Json.Serialization;
using Arcanum.Domain;
using Arcanum.Server.Characters;
using Arcanum.Server.Data;
using Arcanum.Server.Spells;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// База SQLite — один файл. Путь читается из настроек при создании подключения, а не заранее:
// так тесты могут подставить свой файл. Относительный путь считается от папки сервера.
builder.Services.AddDbContext<AppDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var databasePath = Path.Combine(environment.ContentRootPath,
        configuration["Database:Path"] ?? "App_Data/arcanum.db");
    Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
    options.UseSqlite($"Data Source={databasePath}");
});

// Список «сотрудников»: кладовщики создаются заново на каждый запрос.
builder.Services.AddScoped<SpellRepository>();
builder.Services.AddScoped<CharacterRepository>();

// Перечисления в ответах API — текстом ("Srd"), а не номером; ошибки — в едином формате ProblemDetails.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

// Описание API в стандартном формате OpenAPI: по нему строится страница Scalar.
builder.Services.AddOpenApi();

var app = builder.Build();

// При запуске применить миграции, которых в базе ещё нет: новая база создаётся,
// а после обновления кода таблицы перестраиваются без потери сохранённых персонажей.
// Затем в пустую базу загружается справочник заклинаний SRD.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SrdImport.ImportIfEmpty(db);

    // Для разработки в пустую базу кладём демо-персонажа, чтобы было с чем работать.
    // Через кладовщика, а не напрямую: он запоминает порядок ресурсов и особенностей.
    if (app.Environment.IsDevelopment() && !db.Characters.Any())
    {
        await scope.ServiceProvider.GetRequiredService<CharacterRepository>().SaveAsync(DemoCharacters.Aldric());
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.MapOpenApi();                   // /openapi/v1.json — описание API
    app.MapScalarApiReference();        // /scalar — страница, где API можно вызвать из браузера
}

app.MapStaticAssets();

app.MapSpellEndpoints();
app.MapCharacterEndpoints();

// Неизвестный адрес API — честная ошибка 404, а не главная страница клиента.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

// Нужен тестам API: WebApplicationFactory запускает сервер по этому классу.
public partial class Program;

using Arcanum.Server.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// База SQLite — один файл. Относительный путь из настроек считается от папки сервера.
var databasePath = Path.Combine(builder.Environment.ContentRootPath,
    builder.Configuration["Database:Path"] ?? "App_Data/arcanum.db");
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));

var app = builder.Build();

// При запуске применить миграции, которых в базе ещё нет: новая база создаётся,
// а после обновления кода таблицы перестраиваются без потери сохранённых персонажей.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

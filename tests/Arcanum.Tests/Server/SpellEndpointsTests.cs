using System.Net;
using System.Net.Http.Json;
using Arcanum.Domain;
using Arcanum.Server.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanum.Tests.Server;

public class SpellEndpointsTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public SpellEndpointsTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private static Spell Custom(string name = "Огненная стрела") =>
        new() { Name = name, Level = 1, School = "Evocation" };

    private Task<HttpResponseMessage> Put(Guid id, Spell spell) =>
        _client.PutAsJsonAsync($"/api/spells/{id}", spell, ApiFactory.Json);

    [Fact]
    public async Task GetAll_ReturnsWholeCatalog()
    {
        var spells = await _client.GetFromJsonAsync<List<Spell>>("/api/spells", ApiFactory.Json);
        Assert.Equal(319, spells!.Count);
    }

    [Fact]
    public async Task GetAll_FiltersBySearchAndLevel()
    {
        var spells = await _client.GetFromJsonAsync<List<Spell>>("/api/spells?search=fire&level=3", ApiFactory.Json);
        Assert.Contains(spells!, s => s.Name == "Fireball");
        Assert.All(spells!, s => Assert.Equal(3, s.Level));
    }

    [Fact]
    public async Task GetById_FoundAndNotFound()
    {
        var bless = await _client.GetFromJsonAsync<Spell>($"/api/spells/{Spell.SrdId("bless")}", ApiFactory.Json);
        Assert.Equal("Bless", bless!.Name);
        Assert.Equal(SpellSource.Srd, bless.Source);

        var missing = await _client.GetAsync($"/api/spells/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task EnumsAreSentAsText()
    {
        var json = await _client.GetStringAsync($"/api/spells/{Spell.SrdId("bless")}");
        Assert.Contains("\"source\":\"Srd\"", json);
    }

    [Fact]
    public async Task Put_CreatesThenUpdatesCustomSpell()
    {
        var id = Guid.NewGuid();

        var created = await Put(id, Custom());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var updated = await Put(id, Custom("Огненная стрела II"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var loaded = await _client.GetFromJsonAsync<Spell>($"/api/spells/{id}", ApiFactory.Json);
        Assert.Equal("Огненная стрела II", loaded!.Name);
        Assert.Equal(SpellSource.Custom, loaded.Source);
    }

    [Fact]
    public async Task Put_CannotSneakInSrdSource()
    {
        var spell = Custom();
        spell.Source = SpellSource.Srd;
        var id = Guid.NewGuid();

        await Put(id, spell);

        var loaded = await _client.GetFromJsonAsync<Spell>($"/api/spells/{id}", ApiFactory.Json);
        Assert.Equal(SpellSource.Custom, loaded!.Source);
    }

    [Fact]
    public async Task Put_InvalidSpellReturns400WithReason()
    {
        var response = await Put(Guid.NewGuid(), Custom(name: ""));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("название", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Put_SrdSpellIsForbidden()
    {
        var response = await Put(Spell.SrdId("bless"), Custom("Подменённый Bless"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_CustomSpell()
    {
        var id = Guid.NewGuid();
        await Put(id, Custom());

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/spells/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/spells/{id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_SrdSpellIsForbidden()
    {
        var response = await _client.DeleteAsync($"/api/spells/{Spell.SrdId("bless")}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_SpellKnownByCharacterIsConflict()
    {
        var id = Guid.NewGuid();
        await Put(id, Custom());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var aldric = DemoCharacters.Aldric();
            aldric.Spellcasting!.KnownSpellIds.Add(id);
            db.Characters.Add(aldric);
            await db.SaveChangesAsync();
        }

        var response = await _client.DeleteAsync($"/api/spells/{id}");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UnknownApiAddress_Is404NotClientPage()
    {
        var response = await _client.GetAsync("/api/nothing-here");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

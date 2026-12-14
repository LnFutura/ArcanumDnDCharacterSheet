using System.Net;
using System.Net.Http.Json;
using Arcanum.Domain;

namespace Arcanum.Tests.Server;

public class CharacterEndpointsTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public CharacterEndpointsTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private static Character Aldric(DateTime? updatedAt = null)
    {
        var aldric = DemoCharacters.Aldric();
        aldric.UpdatedAt = updatedAt ?? new DateTime(2026, 10, 31, 12, 0, 0, DateTimeKind.Utc);
        return aldric;
    }

    private Task<HttpResponseMessage> Put(Character character) =>
        _client.PutAsJsonAsync($"/api/characters/{character.Id}", character, ApiFactory.Json);

    [Fact]
    public async Task List_IsEmptyOutsideDevelopment()
    {
        // Демо-персонаж кладётся только в режиме разработки, а тесты идут в режиме Testing.
        var list = await _client.GetFromJsonAsync<List<CharacterSummary>>("/api/characters", ApiFactory.Json);
        Assert.Empty(list!);
    }

    [Fact]
    public async Task Put_CreatesThenGetReturnsWholeCharacter()
    {
        var aldric = Aldric();

        var response = await Put(aldric);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var loaded = await _client.GetFromJsonAsync<Character>($"/api/characters/{aldric.Id}", ApiFactory.Json);
        Assert.Equal("Сэр Алдрик Вейн", loaded!.Name);
        Assert.Equal(4, loaded.Features.Count);
        Assert.Equal(ActionKind.BonusAction, loaded.SpecialActions.Single(a => a.Name == "Наложение рук").Kind);
        Assert.Null(loaded.SpecialActions.Single(a => a.Name == "Священное оружие").Kind);
        Assert.Equal(18, loaded.ArmorClass);
        Assert.Equal(DamageRelation.Vulnerable, loaded.Defenses.Single(d => d.DamageType == DamageType.Cold).Relation);
        Assert.Equal(14, loaded.SpellSaveDc);
    }

    [Fact]
    public async Task Put_KeepsOriginFieldsAndLists()
    {
        var aldric = Aldric();
        aldric.Background = "Солдат";
        aldric.Coins.Gold = 9;
        aldric.SkillProficiencies = [Skill.Athletics, Skill.Intimidation];
        aldric.Languages = ["Общий", "Драконий"];
        aldric.Items = [new() { Name = "Набор священника", Weight = 29 }];

        await Put(aldric);

        var loaded = await _client.GetFromJsonAsync<Character>($"/api/characters/{aldric.Id}", ApiFactory.Json);
        Assert.Equal("Солдат", loaded!.Background);
        Assert.Equal(9, loaded.Coins.Gold);
        Assert.Equal([Skill.Athletics, Skill.Intimidation], loaded.SkillProficiencies);
        Assert.Equal(["Общий", "Драконий"], loaded.Languages);
        Assert.Equal(["Набор священника"], loaded.Items.Select(i => i.Name));

        // Клиент получает навыки названиями, а не номерами.
        var json = await _client.GetStringAsync($"/api/characters/{aldric.Id}");
        Assert.Contains("\"skillProficiencies\":[\"Athletics\",\"Intimidation\"]", json);
    }

    [Fact]
    public async Task Put_SameSkillTwice_IsRejected()
    {
        var aldric = Aldric();
        aldric.SkillProficiencies = [Skill.Athletics, Skill.Athletics];

        var response = await Put(aldric);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_NewerVersionReplaces()
    {
        await Put(Aldric());

        var hurt = Aldric(updatedAt: new DateTime(2026, 10, 31, 12, 5, 0, DateTimeKind.Utc));
        hurt.TakeDamage(20);
        var response = await Put(hurt);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var loaded = await _client.GetFromJsonAsync<Character>($"/api/characters/{hurt.Id}", ApiFactory.Json);
        Assert.Equal(hurt.HitPoints.Current, loaded!.HitPoints.Current);
    }

    [Fact]
    public async Task Put_OlderVersionIsConflict()
    {
        await Put(Aldric(updatedAt: new DateTime(2026, 10, 31, 12, 5, 0, DateTimeKind.Utc)));

        var stale = Aldric(updatedAt: new DateTime(2026, 10, 31, 12, 0, 0, DateTimeKind.Utc));
        var response = await Put(stale);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Put_BrokenRulesReturns400WithReasons()
    {
        var broken = Aldric();
        broken.Level = 25;
        broken.HitPoints.Current = 999;

        var response = await Put(broken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains("Уровень", text);
        Assert.Contains("хиты", text);
    }

    [Fact]
    public async Task Put_UnknownSpellIsRejected()
    {
        var aldric = Aldric();
        aldric.Spellcasting!.KnownSpellIds.Add(Guid.NewGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(aldric)).StatusCode);
    }

    [Fact]
    public async Task Put_ConcentrationOnWrongSpellIsRejected()
    {
        var aldric = Aldric();
        aldric.Concentration.Start(Spell.SrdId("cure-wounds"));    // известное, но без концентрации
        var response = await Put(aldric);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Cure Wounds", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Put_ConcentrationOnBlessIsAccepted()
    {
        var aldric = Aldric();
        aldric.Concentration.Start(Spell.SrdId("bless"));
        Assert.Equal(HttpStatusCode.Created, (await Put(aldric)).StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesThenNotFound()
    {
        var aldric = Aldric();
        await Put(aldric);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/characters/{aldric.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/characters/{aldric.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/characters/{aldric.Id}")).StatusCode);
    }

    [Fact]
    public async Task UpdatedAt_ComesBackMarkedAsUtc()
    {
        var aldric = Aldric();
        await Put(aldric);

        var json = await _client.GetStringAsync("/api/characters");
        Assert.Contains("\"updatedAt\":\"2026-10-31T12:00:00Z\"", json);
    }
}

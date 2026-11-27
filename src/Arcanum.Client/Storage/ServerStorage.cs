using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arcanum.Domain;

namespace Arcanum.Client.Storage;

/// <summary>Хранение на сервере через его API.</summary>
public class ServerStorage(HttpClient http)
{
    // Так же, как настроен сервер: имена полей в camelCase, перечисления текстом.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<List<CharacterSummary>> GetAllAsync() =>
        await http.GetFromJsonAsync<List<CharacterSummary>>("api/characters", Json) ?? [];

    public Task<Character?> GetAsync(Guid id) => GetOrNullAsync<Character>($"api/characters/{id}");

    public Task<Spell?> GetSpellAsync(Guid id) => GetOrNullAsync<Spell>($"api/spells/{id}");

    public async Task SaveAsync(Character character)
    {
        var response = await http.PutAsJsonAsync($"api/characters/{character.Id}", character, Json);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(Guid id)
    {
        var response = await http.DeleteAsync($"api/characters/{id}");
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private async Task<T?> GetOrNullAsync<T>(string url)
    {
        var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json);
    }
}

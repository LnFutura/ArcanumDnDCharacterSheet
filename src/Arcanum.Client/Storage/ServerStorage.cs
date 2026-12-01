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

    /// <summary>Заклинания справочника и свои, по названию и уровню; без условий — все.</summary>
    public async Task<List<Spell>> FindSpellsAsync(string? search, int? level)
    {
        var conditions = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) conditions.Add("search=" + Uri.EscapeDataString(search.Trim()));
        if (level is int value) conditions.Add($"level={value}");

        string url = conditions.Count > 0 ? "api/spells?" + string.Join("&", conditions) : "api/spells";
        return await http.GetFromJsonAsync<List<Spell>>(url, Json) ?? [];
    }

    /// <summary>Создать своё заклинание или изменить его.</summary>
    public async Task SaveSpellAsync(Spell spell)
    {
        var response = await http.PutAsJsonAsync($"api/spells/{spell.Id}", spell, Json);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Удалить своё заклинание. Возвращает объяснение сервера, если он отказал, например
    /// заклинание ещё знает другой персонаж; null — заклинания больше нет.
    /// </summary>
    public async Task<string?> DeleteSpellAsync(Guid id)
    {
        var response = await http.DeleteAsync($"api/spells/{id}");
        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound) return null;

        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.Forbidden)
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
            if (!string.IsNullOrWhiteSpace(problem?.Detail)) return problem.Detail;
        }
        response.EnsureSuccessStatusCode();
        return null;
    }

    /// <summary>Нужная часть ответа сервера об ошибке (RFC 9457).</summary>
    private sealed record Problem(string? Detail);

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

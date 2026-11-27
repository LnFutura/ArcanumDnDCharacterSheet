using System.Text.Json;
using Arcanum.Domain;
using Arcanum.Domain.Creation;
using Microsoft.JSInterop;

namespace Arcanum.Client.Storage;

/// <summary>
/// Хранит на этом устройстве незаконченного нового персонажа: мастер создания можно закрыть и продолжить позже.
/// Черновик один и на сервер не уходит: пока персонаж не создан, синхронизировать нечего.
/// </summary>
public class DraftMemory(IJSRuntime js)
{
    private const string Key = "arcanum.newCharacter";

    public async Task<CharacterDraft?> GetAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
            var draft = json is null ? null : JsonSerializer.Deserialize<CharacterDraft>(json);
            return draft is not null && IsUsable(draft) ? draft : null;
        }
        catch (Exception error) when (error is JSException or JsonException)
        {
            // Хранилище запрещено или запись испорчена: мастер начнёт с чистого листа.
            return null;
        }
    }

    public async Task SetAsync(CharacterDraft draft)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(draft));
        }
        catch (JSException)
        {
            // Без хранилища черновик просто не переживёт закрытие страницы.
        }
    }

    public async Task ClearAsync()
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", Key);
        }
        catch (JSException)
        {
            // Нечего очищать, если хранилище недоступно.
        }
    }

    // Запись могла остаться от другой версии приложения. Черновик обращается к этим спискам по номеру
    // характеристики, поэтому неполный список сломал бы экран.
    private static bool IsUsable(CharacterDraft draft)
    {
        int abilities = Enum.GetValues<AbilityType>().Length;
        return draft.Assigned?.Length == abilities && draft.Rolls?.Length == abilities && draft.Bought?.Length == abilities
            && draft.Custom is { Abilities: not null, Skills: not null }
            && draft.Languages is not null && draft.ClassSkills is not null && draft.WeaponMasteries is not null;
    }
}

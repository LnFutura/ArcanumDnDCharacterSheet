using Microsoft.JSInterop;

namespace Arcanum.Client.Storage;

/// <summary>
/// Запоминает на этом устройстве, каким персонажем играли. Браузер может запретить хранилище,
/// например в приватном режиме: тогда приложение просто начнёт с экрана выбора.
/// </summary>
public class ActiveCharacterMemory(IJSRuntime js)
{
    private const string Key = "arcanum.activeCharacter";

    public async Task<Guid?> GetAsync()
    {
        try
        {
            return Guid.TryParse(await js.InvokeAsync<string?>("localStorage.getItem", Key), out var id) ? id : null;
        }
        catch (JSException)
        {
            return null;
        }
    }

    public async Task SetAsync(Guid id)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Key, id.ToString());
        }
        catch (JSException)
        {
            // Без хранилища выбор просто не переживёт перезагрузку.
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
}

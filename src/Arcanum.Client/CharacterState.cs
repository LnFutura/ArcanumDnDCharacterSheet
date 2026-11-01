using Arcanum.Client.Storage;
using Arcanum.Domain;

namespace Arcanum.Client;

/// <summary>
/// Активный персонаж в браузере. Экраны читают его отсюда, а меняют только через Apply и TryApply:
/// так любая правка получает время изменения, уходит на сохранение и перерисовывает подписанные экраны.
/// </summary>
public class CharacterState(ServerStorage storage)
{
    private Task _saving = Task.CompletedTask;
    private bool _hasUnsavedChange;

    public Character? Character { get; private set; }

    /// <summary>Карточки заклинаний, которые знает персонаж.</summary>
    public IReadOnlyDictionary<Guid, Spell> Spells { get; private set; } = new Dictionary<Guid, Spell>();

    public bool IsLoading { get; private set; }
    public string? LoadError { get; private set; }
    public string? SaveError { get; private set; }

    /// <summary>Завершится, когда на сервер уйдёт последняя правка.</summary>
    public Task WhenSaved => _saving;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        IsLoading = true;
        LoadError = null;
        Changed?.Invoke();

        try
        {
            // Выбор активного персонажа появится вместе с экраном «Персонажи», пока берётся первый.
            var first = (await storage.GetAllAsync()).FirstOrDefault();
            Character = first is null ? null : await storage.GetAsync(first.Id);
            Spells = await LoadSpellsAsync(Character);
        }
        catch (HttpRequestException)
        {
            LoadError = "Сервер недоступен.";
        }
        finally
        {
            IsLoading = false;
            Changed?.Invoke();
        }
    }

    /// <summary>Правка, которая не может быть отклонена, например урон.</summary>
    public void Apply(Action<Character> change)
    {
        if (Character is null) return;

        change(Character);
        Commit();
    }

    /// <summary>Правка с проверкой в домене. Возвращает текст ошибки; тогда персонаж не менялся и не сохраняется.</summary>
    public string? TryApply(Func<Character, string?> change)
    {
        if (Character is null) return "Персонаж не загружен.";

        var error = change(Character);
        if (error is null)
        {
            Commit();
        }
        return error;
    }

    private void Commit()
    {
        Character!.UpdatedAt = DateTime.UtcNow;
        Changed?.Invoke();

        _hasUnsavedChange = true;
        if (_saving.IsCompleted)
        {
            _saving = SaveChangesAsync();
        }
    }

    // Правки идут быстрее ответов сервера. Одновременно уходит один запрос, а персонаж сохраняется
    // целиком, поэтому следующий запрос сразу содержит все правки, накопленные за время ожидания.
    private async Task SaveChangesAsync()
    {
        while (_hasUnsavedChange)
        {
            _hasUnsavedChange = false;
            try
            {
                await storage.SaveAsync(Character!);
                SaveError = null;
            }
            catch (HttpRequestException)
            {
                SaveError = "Не удалось сохранить изменения.";
                Changed?.Invoke();
            }
        }
    }

    private async Task<IReadOnlyDictionary<Guid, Spell>> LoadSpellsAsync(Character? character)
    {
        var ids = character?.Spellcasting?.KnownSpellIds ?? [];
        var spells = await Task.WhenAll(ids.Select(storage.GetSpellAsync));
        return spells.OfType<Spell>().ToDictionary(s => s.Id);
    }
}

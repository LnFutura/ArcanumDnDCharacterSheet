using Arcanum.Client.Storage;
using Arcanum.Domain;

namespace Arcanum.Client;

/// <summary>
/// Персонажи в браузере. Экраны читают их отсюда, а активного меняют только через Apply и TryApply:
/// так любая правка получает время изменения, уходит на сохранение и перерисовывает подписанные экраны.
/// </summary>
public class CharacterState(ServerStorage storage, ActiveCharacterMemory memory)
{
    private const string ServerUnavailable = "Сервер недоступен.";

    private List<Character> _characters = [];
    private Task _saving = Task.CompletedTask;
    private bool _hasUnsavedChange;

    /// <summary>Все персонажи: те, кем играли недавно, идут первыми.</summary>
    public IReadOnlyList<Character> Characters => _characters;

    /// <summary>Персонаж, которым играют; null — пока никого не выбрали.</summary>
    public Character? Character { get; private set; }

    /// <summary>Карточки заклинаний, которые знает активный персонаж.</summary>
    public IReadOnlyDictionary<Guid, Spell> Spells { get; private set; } = new Dictionary<Guid, Spell>();

    public bool IsLoaded { get; private set; }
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
            // Персонажи нужны целиком: на карточках хиты, КБ и характеристики. Без сети их всё равно
            // придётся хранить на телефоне полностью, поэтому отдельный облегчённый список не нужен.
            var summaries = await storage.GetAllAsync();
            var characters = await Task.WhenAll(summaries.Select(s => storage.GetAsync(s.Id)));
            _characters = characters.OfType<Character>().OrderByDescending(c => c.UpdatedAt).ToList();

            var remembered = await memory.GetAsync();
            Character = _characters.FirstOrDefault(c => c.Id == remembered);
            Spells = await LoadSpellsAsync(Character);
            IsLoaded = true;
        }
        catch (HttpRequestException)
        {
            LoadError = ServerUnavailable;
        }
        finally
        {
            IsLoading = false;
            Changed?.Invoke();
        }
    }

    /// <summary>Сделать персонажа активным и запомнить выбор. Возвращает текст ошибки или null.</summary>
    public async Task<string?> SelectAsync(Guid id)
    {
        var character = _characters.FirstOrDefault(c => c.Id == id);
        if (character is null) return "Такого персонажа нет.";

        await WhenSaved;
        try
        {
            Spells = await LoadSpellsAsync(character);
        }
        catch (HttpRequestException)
        {
            return ServerUnavailable;
        }

        Character = character;
        await memory.SetAsync(id);
        Changed?.Invoke();
        return null;
    }

    /// <summary>
    /// Сохранить нового персонажа и сделать его активным: его создают, чтобы им играть.
    /// Возвращает текст ошибки или null.
    /// </summary>
    public async Task<string?> CreateAsync(Character character)
    {
        await WhenSaved;
        IReadOnlyDictionary<Guid, Spell> spells;
        try
        {
            await storage.SaveAsync(character);
            spells = await LoadSpellsAsync(character);
        }
        catch (HttpRequestException)
        {
            return ServerUnavailable;
        }

        _characters.Insert(0, character);
        Character = character;
        Spells = spells;
        await memory.SetAsync(character.Id);
        Changed?.Invoke();
        return null;
    }

    /// <summary>Создать копию сразу за оригиналом. Возвращает текст ошибки или null.</summary>
    public async Task<string?> DuplicateAsync(Guid id)
    {
        var original = _characters.FirstOrDefault(c => c.Id == id);
        if (original is null) return "Такого персонажа нет.";

        await WhenSaved;
        var copy = original.Duplicate(DateTime.UtcNow);
        try
        {
            await storage.SaveAsync(copy);
        }
        catch (HttpRequestException)
        {
            return ServerUnavailable;
        }

        _characters.Insert(_characters.IndexOf(original) + 1, copy);
        Changed?.Invoke();
        return null;
    }

    /// <summary>Удалить персонажа. Возвращает текст ошибки или null.</summary>
    public async Task<string?> DeleteAsync(Guid id)
    {
        await WhenSaved;
        try
        {
            await storage.DeleteAsync(id);
        }
        catch (HttpRequestException)
        {
            return ServerUnavailable;
        }

        _characters.RemoveAll(c => c.Id == id);
        if (Character?.Id == id)
        {
            Character = null;
            Spells = new Dictionary<Guid, Spell>();
            await memory.ClearAsync();
        }
        Changed?.Invoke();
        return null;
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

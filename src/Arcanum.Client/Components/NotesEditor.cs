using Microsoft.AspNetCore.Components;

namespace Arcanum.Client.Components;

/// <summary>
/// Основа правки на месте на экране «Заметки»: набранный текст сохраняется сам после короткой паузы,
/// выбор из вариантов — сразу. Кнопки «Сохранить» нет, поэтому несохранённое дописывается и при уходе с экрана.
/// </summary>
public abstract class NotesEditor : ComponentBase, IDisposable
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(700);

    private readonly DelayedAction _saving;

    protected NotesEditor() => _saving = new DelayedAction(TypingPause, SaveAndShow);

    [Inject] protected CharacterState State { get; set; } = default!;

    /// <summary>Почему последняя правка не сохранилась; null — сохранилась.</summary>
    protected string? Problem { get; private set; }

    protected bool IsWaiting => _saving.IsPending;

    /// <summary>Записать правку в персонажа. Возвращает текст ошибки или null.</summary>
    protected abstract string? Save();

    /// <summary>Правка набором текста: сохранится после паузы.</summary>
    protected void Typed(Action change)
    {
        change();
        _saving.Schedule();
    }

    /// <summary>Правка выбором: сохраняется сразу вместе с тем, что успели набрать.</summary>
    protected void Picked(Action change)
    {
        change();
        SaveNow();
    }

    /// <summary>Сохранить, не дожидаясь паузы. false — правка отклонена, причина в Problem.</summary>
    protected bool SaveNow()
    {
        _saving.Cancel();
        Problem = Save();
        return Problem is null;
    }

    /// <summary>Забыть несохранённое: запись удаляют, и дописывать её при закрытии редактора нельзя.</summary>
    protected void Discard() => _saving.Cancel();

    protected static string Text(ChangeEventArgs e) => e.Value as string ?? "";

    public void Dispose()
    {
        // Редактор закрывают и переходом на другую вкладку: набранное за последнюю паузу не должно пропасть.
        if (_saving.IsPending)
        {
            _saving.Cancel();
            Save();
        }
    }

    private void SaveAndShow()
    {
        Problem = Save();
        StateHasChanged();
    }
}

using Arcanum.Domain;
using Microsoft.AspNetCore.Components;

namespace Arcanum.Client.Components;

/// <summary>
/// Основа разделов правки на «Статах». Раздел не меняет персонажа сам: правка идёт через CharacterState,
/// поэтому получает время изменения и сразу сохраняется, а отказ домена показывается игроку.
/// </summary>
public abstract class StatsEditSection : ComponentBase
{
    [Inject] protected CharacterState State { get; set; } = default!;

    [Parameter, EditorRequired] public Character Character { get; set; } = default!;
    [Parameter] public EventCallback<string> OnSay { get; set; }

    /// <summary>Правка, которую домен может отклонить. true — принята.</summary>
    protected async Task<bool> Try(Func<Character, string?> change)
    {
        var error = State.TryApply(change);
        if (error is not null) await OnSay.InvokeAsync(error);
        return error is null;
    }

    protected void Do(Action<Character> change) => State.Apply(change);

    protected static string Text(ChangeEventArgs e) => e.Value as string ?? "";

    protected static int? Number(ChangeEventArgs e) => int.TryParse(Text(e).Trim(), out int value) ? value : null;
}

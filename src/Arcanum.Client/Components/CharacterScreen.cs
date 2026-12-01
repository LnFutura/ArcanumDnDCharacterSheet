using Microsoft.AspNetCore.Components;

namespace Arcanum.Client.Components;

/// <summary>
/// Основа экранов-вкладок активного персонажа: загружает персонажей, если экран открыт первым,
/// перерисовывается при любой правке и уводит на экран выбора, когда играть некем.
/// </summary>
public abstract class CharacterScreen : ComponentBase, IDisposable
{
    [Inject] protected CharacterState State { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        State.Changed += StateHasChanged;
        if (!State.IsLoaded)
        {
            await State.LoadAsync();
        }

        // Вкладка открывается с последним персонажем; если его нет, выбирать придётся сейчас.
        if (State is { IsLoaded: true, Character: null })
        {
            Navigation.NavigateTo("characters", replace: true);
        }
    }

    public virtual void Dispose() => State.Changed -= StateHasChanged;
}

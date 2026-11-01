namespace Arcanum.Domain;

/// <summary>Что персонаж уже потратил в текущем ходу.</summary>
public class TurnState
{
    public bool ActionUsed { get; set; }
    public bool BonusActionUsed { get; set; }
    public bool ReactionUsed { get; set; }

    /// <summary>Ячейка на заклинание за этот ход: правила разрешают потратить только одну.</summary>
    public bool SlotSpent { get; set; }

    /// <summary>Спасбросок от смерти этого хода: бросок делается один раз, в начале хода.</summary>
    public bool DeathSaveRolled { get; set; }

    public bool IsUsed(ActionKind kind) => kind switch
    {
        ActionKind.Action => ActionUsed,
        ActionKind.BonusAction => BonusActionUsed,
        ActionKind.Reaction => ReactionUsed,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public void Use(ActionKind kind) => Set(kind, true);

    /// <summary>Отметка вручную: игрок мог потратить действие на то, чего нет в списке.</summary>
    public void Toggle(ActionKind kind) => Set(kind, !IsUsed(kind));

    public void Reset()
    {
        ActionUsed = false;
        BonusActionUsed = false;
        ReactionUsed = false;
        SlotSpent = false;
        DeathSaveRolled = false;
    }

    private void Set(ActionKind kind, bool used)
    {
        switch (kind)
        {
            case ActionKind.Action: ActionUsed = used; break;
            case ActionKind.BonusAction: BonusActionUsed = used; break;
            case ActionKind.Reaction: ReactionUsed = used; break;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }
}

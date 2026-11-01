namespace Arcanum.Domain;

/// <summary>Концентрация на заклинании. Заклинание задаётся ссылкой на запись справочника.</summary>
public class Concentration
{
    public const int MinSaveDc = 10;
    public const int MaxSaveDc = 30;

    public bool IsActive { get; set; }
    public Guid? SpellId { get; set; }

    /// <summary>Сложность проверки при уроне: половина урона с округлением вниз, от 10 до 30.</summary>
    public static int SaveDc(int damage) => Math.Clamp(damage / 2, MinSaveDc, MaxSaveDc);

    public void Start(Guid? spellId = null)
    {
        IsActive = true;
        SpellId = spellId;
    }

    /// <summary>Сменить заклинание, не трогая сам факт концентрации.</summary>
    public void SetSpell(Guid? spellId) => SpellId = spellId;

    // При потере концентрации заклинание забывается: в следующий раз игрок выберет его заново.
    public void Stop()
    {
        IsActive = false;
        SpellId = null;
    }
}

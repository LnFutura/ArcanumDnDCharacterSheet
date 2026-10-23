namespace Arcanum.Domain;

/// <summary>Концентрация на заклинании. Заклинание задаётся ссылкой на запись справочника.</summary>
public class Concentration
{
    public bool IsActive { get; set; }
    public Guid? SpellId { get; set; }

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

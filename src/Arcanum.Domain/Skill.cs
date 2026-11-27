namespace Arcanum.Domain;

public enum Skill
{
    Acrobatics,
    AnimalHandling,
    Arcana,
    Athletics,
    Deception,
    History,
    Insight,
    Intimidation,
    Investigation,
    Medicine,
    Nature,
    Perception,
    Performance,
    Persuasion,
    Religion,
    SleightOfHand,
    Stealth,
    Survival,
}

public static class SkillExtensions
{
    /// <summary>Характеристика, по которой проверяется навык. Единственное место, где они сопоставляются.</summary>
    public static AbilityType Ability(this Skill skill) => skill switch
    {
        Skill.Athletics => AbilityType.Strength,
        Skill.Acrobatics or Skill.SleightOfHand or Skill.Stealth => AbilityType.Dexterity,
        Skill.Arcana or Skill.History or Skill.Investigation or Skill.Nature or Skill.Religion => AbilityType.Intelligence,
        Skill.AnimalHandling or Skill.Insight or Skill.Medicine or Skill.Perception or Skill.Survival => AbilityType.Wisdom,
        Skill.Deception or Skill.Intimidation or Skill.Performance or Skill.Persuasion => AbilityType.Charisma,
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, null),
    };
}

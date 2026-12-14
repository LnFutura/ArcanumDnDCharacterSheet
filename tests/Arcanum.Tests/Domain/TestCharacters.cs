using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

/// <summary>
/// Стабильный персонаж для тестов: драконорождённый паладин
/// 5 уровня, сопротивление огню, ячейки 4/2. Демо-персонаж может меняться, а тесты опираются на этого.
/// </summary>
public static class TestCharacters
{
    public static readonly Guid Bless = Spell.SrdId("bless");
    public static readonly Guid CureWounds = Spell.SrdId("cure-wounds");

    public static Character Paladin() => new()
    {
        Name = "Тестовый Паладин",
        Species = "Драконорождённый",
        CharacterClass = "Паладин",
        Level = 5,
        HitDie = 10,
        Armor = [new() { Name = "Латы", ArmorClass = 18, Dexterity = DexterityLimit.None, Weight = 65 }],
        Speed = 30,
        Abilities = new Abilities
        {
            Strength = new() { Score = 18 },
            Dexterity = new() { Score = 10 },
            Constitution = new() { Score = 14 },
            Intelligence = new() { Score = 8 },
            Wisdom = new() { Score = 12, IsSaveProficient = true },
            Charisma = new() { Score = 16, IsSaveProficient = true },
        },
        HitPoints = new() { Current = 44, Max = 44, Temp = 0 },
        Spellcasting = new()
        {
            Ability = AbilityType.Charisma,
            SlotLevels =
            [
                new() { Level = 1, Current = 4, Max = 4 },
                new() { Level = 2, Current = 2, Max = 2 },
            ],
            KnownSpellIds = [Bless, CureWounds],
        },
        Resources =
        [
            new() { Name = "Возложение рук", Icon = "GiHealingShield", Current = 25, Max = 25, Recharge = RechargeType.LongRest },
            new() { Name = "Божественный канал", Icon = "GiHolySymbol", Current = 1, Max = 1, Recharge = RechargeType.ShortRest },
            new() { Name = "Дыхание дракона", Icon = "GiDragonBreath", Current = 1, Max = 1, Recharge = RechargeType.ShortRest,
                    Damage = "2d6 fire", SaveAbility = AbilityType.Dexterity, SaveDc = 13 },
            new() { Name = "Божественное чутьё", Icon = "GiEnlightenment", Current = 4, Max = 4, Recharge = RechargeType.LongRest },
        ],
        Defenses = [new() { DamageType = DamageType.Fire, Relation = DamageRelation.Resist }],
        Features = [new() { Name = "Тёмное зрение", Description = "Видишь в темноте на 60 футов." }],
    };

    public static Spell BlessSpell() => new()
    {
        Id = Bless, Name = "Bless", Level = 1, RequiresConcentration = true, Source = SpellSource.Srd,
    };

    public static Spell CureWoundsSpell() => new()
    {
        Id = CureWounds, Name = "Cure Wounds", Level = 1, Source = SpellSource.Srd,
    };
}

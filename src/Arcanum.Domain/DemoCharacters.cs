namespace Arcanum.Domain;

/// <summary>Демо-персонаж для первого запуска и разработки: сэр Алдрик Вейн из дизайна прототипа.</summary>
public static class DemoCharacters
{
    // Постоянный Id: и телефон, и сервер создают одного и того же демо-персонажа, а не двух разных.
    public static readonly Guid AldricId = new("a1d71c00-0000-4000-8000-000000000001");

    public static Character Aldric() => new()
    {
        Id = AldricId,
        Name = "Сэр Алдрик Вейн",
        Race = "Человек",
        CharacterClass = "Паладин",
        Subclass = "Клятва Преданности",
        Level = 6,
        HitDie = 10,
        ArmorClass = 18,
        Speed = 30,
        Abilities = new Abilities
        {
            Strength = new() { Score = 16 },
            Dexterity = new() { Score = 10 },
            Constitution = new() { Score = 14 },
            Intelligence = new() { Score = 8 },
            Wisdom = new() { Score = 12, IsSaveProficient = true },
            Charisma = new() { Score = 16, IsSaveProficient = true },
        },
        HitPoints = new() { Current = 47, Max = 58, Temp = 5 },
        Spellcasting = new()
        {
            Ability = AbilityType.Charisma,
            SlotLevels =
            [
                new() { Level = 1, Current = 3, Max = 4 },
                new() { Level = 2, Current = 2, Max = 2 },
            ],
            KnownSpellIds = new[] { "bless", "cure-wounds", "shield-of-faith", "lesser-restoration", "aid" }
                .Select(Spell.SrdId).ToList(),
        },
        Resources =
        [
            new() { Name = "Божественный канал", Icon = "GiHolySymbol", Current = 1, Max = 2, Recharge = RechargeType.ShortRest },
            new() { Name = "Наложение рук", Icon = "GiHealingShield", Current = 30, Max = 30, Recharge = RechargeType.LongRest },
        ],
        Defenses =
        [
            new() { DamageType = DamageType.Fire, Relation = DamageRelation.Resist },
            new() { DamageType = DamageType.Poison, Relation = DamageRelation.Immune },
            new() { DamageType = DamageType.Cold, Relation = DamageRelation.Vulnerable },
        ],
        Features =
        [
            new() { Name = "Аура защиты", Description = "Ты и союзники в пределах 10 футов получают бонус к спасброскам, равный модификатору Харизмы (+3)." },
            new() { Name = "Божественная кара", Description = "При попадании в ближнем бою можешь потратить ячейку заклинания, чтобы нанести +2d8 урона излучением (+1d8 за каждый уровень ячейки выше первого; +1d8 нежити и исчадиям)." },
            new() { Name = "Священное оружие", Description = "Божественный канал: действием придаёшь оружию бонус к атакам, равный модификатору Харизмы, и свечение на 1 минуту." },
            new() { Name = "Божественное здоровье", Description = "Иммунитет к болезням." },
            new() { Name = "Боевой стиль: Оборона", Description = "+1 к КД, пока носишь доспех (уже учтено в значении КД)." },
        ],
    };
}

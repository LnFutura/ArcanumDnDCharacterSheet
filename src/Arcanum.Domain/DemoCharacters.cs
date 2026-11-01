namespace Arcanum.Domain;

/// <summary>Демо-персонаж для первого запуска и разработки: сэр Алдрик Вейн из дизайна прототипа.</summary>
public static class DemoCharacters
{
    // Постоянный Id: и телефон, и сервер создают одного и того же демо-персонажа, а не двух разных.
    public static readonly Guid AldricId = new("a1d71c00-0000-4000-8000-000000000001");

    public static Character Aldric()
    {
        var channelDivinity = new Resource { Name = "Божественный канал", Icon = "GiHolySymbol", Current = 2, Max = 2, Recharge = RechargeType.OneOnShortRest };
        var layOnHands = new Resource { Name = "Наложение рук", Icon = "GiHealingShield", Current = 30, Max = 30, Recharge = RechargeType.LongRest };
        var divineSmite = Spell.SrdId("divine-smite");

        return new Character
        {
            Id = AldricId,
            Name = "Сэр Алдрик Вейн",
            Species = "Человек",
            CharacterClass = "Паладин",
            Subclass = "Клятва Преданности",
            Level = 6,
            HitDie = 10,
            Speed = 30,
            AttacksPerAction = 2,
            SaveBonusAbility = AbilityType.Charisma,
            HasHeroicInspiration = true,
            GainsInspirationOnLongRest = true,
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
            ArmorParts =
            [
                new() { Name = "Кольчуга", Value = 16 },
                new() { Name = "Щит", Value = 2 },
            ],
            Spellcasting = new()
            {
                Ability = AbilityType.Charisma,
                SlotLevels =
                [
                    new() { Level = 1, Current = 3, Max = 4 },
                    new() { Level = 2, Current = 2, Max = 2 },
                ],
                KnownSpellIds = new[] { "bless", "divine-smite", "shield-of-faith", "cure-wounds", "lesser-restoration", "aid" }
                    .Select(Spell.SrdId).ToList(),
            },
            Resources =
            [
                channelDivinity,
                layOnHands,
                new() { Name = "Кара паладина", Current = 1, Max = 1, Recharge = RechargeType.LongRest, FreeSpellId = divineSmite },
            ],
            Weapons =
            [
                new()
                {
                    Name = "Длинный меч", DamageDice = "1d8", DamageType = DamageType.Slashing, Range = "5 фт",
                    Description = "Мастерство «Ослабление»: при попадании цель совершает следующий бросок атаки с помехой до начала вашего следующего хода.",
                },
                new()
                {
                    Name = "Метательное копьё", DamageDice = "1d6", DamageType = DamageType.Piercing, IsMelee = false, Range = "30/120 фт",
                    Description = "Метательное оружие. Мастерство «Замедление»: при попадании и нанесении урона скорость цели уменьшается на 10 фт до начала вашего следующего хода.",
                },
            ],
            SpecialActions =
            [
                new()
                {
                    Name = "Священное оружие", Icon = "☀︎", ResourceId = channelDivinity.Id, EffectMinutes = 10, MeleeBonusAbility = AbilityType.Charisma,
                    Description = "Когда вы совершаете действие «Атака», оружие ближнего боя в руке получает бонус Харизмы к броскам атаки и излучает яркий свет на 20 фт. Длится 10 минут.",
                },
                new()
                {
                    Name = "Наложение рук", Icon = "✚", Kind = ActionKind.BonusAction, ResourceId = layOnHands.Id, IsHealing = true,
                    Description = "Касанием восстановите хиты из запаса (5 × уровень паладина). Вместо лечения можно потратить 5 из запаса, чтобы снять с существа состояние «Отравлен».",
                },
                new()
                {
                    Name = "Божественное чувство", Icon = "◉", Kind = ActionKind.BonusAction, ResourceId = channelDivinity.Id, EffectMinutes = 10,
                    Description = "10 минут вы знаете расположение исчадий, небожителей и нежити в пределах 60 фт, а также освящённых и осквернённых мест.",
                },
            ],
            Defenses =
            [
                new() { DamageType = DamageType.Fire, Relation = DamageRelation.Resist },
                new() { DamageType = DamageType.Poison, Relation = DamageRelation.Immune },
                new() { DamageType = DamageType.Cold, Relation = DamageRelation.Vulnerable },
            ],
            Features =
            [
                new() { Name = "Аура защиты", Description = "Вы и союзники в пределах 10 футов получаете бонус к спасброскам, равный модификатору Харизмы, минимум +1." },
                new() { Name = "Кара паладина", Description = "Божественная кара всегда подготовлена. Раз за долгий отдых её можно наложить без ячейки." },
                new() { Name = "Дополнительная атака", Description = "Действием «Атака» вы совершаете две атаки." },
                new() { Name = "Находчивость", Description = "Человек получает Героическое вдохновение после каждого долгого отдыха." },
            ],
        };
    }
}

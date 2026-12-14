using Arcanum.Domain.Creation;

namespace Arcanum.Domain;

/// <summary>Демо-персонажи для первого запуска и разработки, из макета экрана выбора.</summary>
public static class DemoCharacters
{
    // Постоянный Id: и телефон, и сервер создают одного и того же демо-персонажа, а не двух разных.
    public static readonly Guid AldricId = new("a1d71c00-0000-4000-8000-000000000001");

    /// <summary>Все демо-персонажи. Время правки в прошлом, чтобы на экране выбора было что показать.</summary>
    public static List<Character> All(DateTime now)
    {
        var characters = new (Character Character, TimeSpan Age)[]
        {
            (Cyren(), TimeSpan.FromDays(1)),
            (Aldric(), TimeSpan.FromDays(3)),
            (Myrra(), TimeSpan.FromDays(3.1)),
            (Brokk(), TimeSpan.FromDays(14)),
            (Iva(), TimeSpan.FromDays(30)),
        };
        foreach (var (character, age) in characters)
        {
            character.UpdatedAt = now - age;
        }
        characters[1].Character.Journal = AldricJournal(now);
        return characters.Select(c => c.Character).ToList();
    }

    // Записи из макета экрана «Заметки». Время считается от «сейчас», чтобы даты в журнале не устаревали.
    private static List<JournalEntry> AldricJournal(DateTime now)
    {
        DateTime lastSession = now.AddDays(-2), earlierSession = now.AddDays(-9);
        return
        [
            new()
            {
                Title = "Вальгрен", Category = JournalCategory.Place, CreatedAt = earlierSession, UpdatedAt = earlierSession,
                Text = "Деревня в долине, туман не уходит даже днём. Таверна «Синий фонарь», хозяин Арно продаёт сведения за выпивку.",
            },
            new()
            {
                Title = "Мадам Вельна", Category = JournalCategory.Person, CreatedAt = earlierSession.AddHours(1), UpdatedAt = earlierSession.AddHours(1),
                Text = "Гадалка у моста. Говорит загадками. Сказала, что меч найдётся «там, где спят крылья». Доверять осторожно.",
            },
            new()
            {
                Title = "Сессия 12: итоги", Category = JournalCategory.Other, CreatedAt = lastSession, UpdatedAt = now.AddDays(-1),
                Text = "Добрались до Вальгрена к ночи. В таверне «Синий фонарь» хозяин Арно рассказал о пропавших пастухах и о старой мельнице, "
                    + "где по ночам горит свет. Ива нашла на дороге следы волков, слишком крупные для обычных.\n\n"
                    + "На мельнице нас ждали три тени. Сайрен сжёг двоих, третья ушла сквозь стену. Внутри нашли дневник мельника: "
                    + "последние страницы вырваны, на обложке знак — крыло в круге.\n\n"
                    + "Мирра считает, что знак принадлежит ордену, о котором говорила гадалка. Решили утром идти к мосту и расспросить Вельну ещё раз.\n\n"
                    + "Не забыть: Арно должен нам за пастухов 10 зм. Брокк обещал вернуть ему топор.",
            },
            new()
            {
                Title = "Вернуть серебряный символ", Category = JournalCategory.Quest, IsPinned = true,
                CreatedAt = lastSession.AddHours(1), UpdatedAt = lastSession.AddHours(1),
                Text = "Отец Ивар просит вернуть символ, украденный из часовни. Вор ушёл по старой мельничной дороге на север. "
                    + "Награда — 50 зм и благословение храма.",
            },
        ];
    }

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
            Campaign = "Тени Барового",
            Alignment = "Законно-добрый",
            Appearance = "Высокий, светловолосый, на щеке старый шрам от когтей. Поверх кольчуги белый табард с солнцем.",
            Biography = "Младший сын обедневшего рыцарского дома. В шестнадцать ушёл послушником в храм Утреннего Света, "
                + "учился письму и молитвам. Клятву принёс после того, как туман забрал его родную деревню, и с тех пор ищет, "
                + "откуда этот туман приходит. Не любит говорить о семье и не пьёт вина.",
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
            Armor = [Armor("chain-mail"), Armor(CreationCatalog.ShieldId)],
            Items =
            [
                new() { Name = "Священный символ", Category = ItemCategory.Trinket, Weight = 1, IsEquipped = true, Description = "Амулет ордена. Фокусировка для заклинаний паладина." },
                new() { Name = "Зелье лечения", Category = ItemCategory.Potion, Weight = 0.5, Quantity = 2, Description = "Действием выпить или дать другому: восстанавливает 2к4 + 2 хита." },
                new() { Name = "Рационы", Category = ItemCategory.Supplies, Weight = 2, Quantity = 6, Description = "Сухой паёк на один день." },
                new() { Name = "Факел", Category = ItemCategory.Supplies, Weight = 1, Quantity = 4, Description = "Горит час: яркий свет на 20 фт и тусклый ещё на 20 фт." },
                new() { Name = "Набор путешественника", Category = ItemCategory.Gear, Weight = 55, Description = "Рюкзак, спальник, трутница, бурдюк, верёвка и прочее для дороги." },
                new() { Name = "Верёвка пеньковая, 50 фт", Category = ItemCategory.Gear, Weight = 5 },
                new() { Name = "Письмо настоятеля", Category = ItemCategory.Papers, Description = "Рекомендация к бургомистру Валлаки." },
                new() { Name = "Набор для починки доспехов", Category = ItemCategory.Tools, Weight = 2 },
            ],
            Coins = new() { Gold = 17, Silver = 8 },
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
                    Name = "Длинный меч", DamageDice = "1d8", DamageType = DamageType.Slashing, Range = "5 фт", Weight = 3,
                    Description = "Мастерство «Ослабление»: при попадании цель совершает следующий бросок атаки с помехой до начала вашего следующего хода.",
                },
                new()
                {
                    Name = "Метательное копьё", DamageDice = "1d6", DamageType = DamageType.Piercing, IsMelee = false, Range = "30/120 фт",
                    Quantity = 6, Weight = 2,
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

    private static Character Cyren() => new()
    {
        Id = new("c7e10000-0000-4000-8000-000000000002"),
        Name = "Сайрен Пепельный",
        Species = "Тифлинг",
        CharacterClass = "Волшебник",
        Subclass = "Школа воплощения",
        Level = 7,
        HitDie = 6,
        Campaign = "Тени Барового",
        Abilities = Scores(8, 14, 14, 18, 12, 10, AbilityType.Intelligence, AbilityType.Wisdom),
        HitPoints = new() { Current = 40, Max = 44 },
        Items =
        [
            new() { Name = "Магическая фокусировка (кристалл)", Category = ItemCategory.Trinket, Weight = 1, IsEquipped = true },
            new() { Name = "Книга заклинаний", Category = ItemCategory.Papers, Weight = 3 },
            new() { Name = "Набор учёного", Category = ItemCategory.Gear, Weight = 22 },
        ],
        Coins = new() { Gold = 42 },
        Spellcasting = new()
        {
            Ability = AbilityType.Intelligence,
            SlotLevels =
            [
                new() { Level = 1, Current = 4, Max = 4 },
                new() { Level = 2, Current = 3, Max = 3 },
                new() { Level = 3, Current = 3, Max = 3 },
                new() { Level = 4, Current = 1, Max = 1 },
            ],
            KnownSpellIds = new[] { "fire-bolt", "magic-missile", "shield", "misty-step", "fireball" }
                .Select(Spell.SrdId).ToList(),
        },
        Weapons =
        [
            new() { Name = "Кинжал", Ability = AbilityType.Dexterity, DamageDice = "1d4", DamageType = DamageType.Piercing, Range = "5 фт", Weight = 1, Description = "Фехтовальное лёгкое оружие." },
        ],
    };

    private static Character Myrra() => new()
    {
        Id = new("c7e10000-0000-4000-8000-000000000003"),
        Name = "Мирра Тенелист",
        Species = "Эльф",
        CharacterClass = "Колдун",
        Subclass = "Великий Древний",
        Level = 5,
        HitDie = 8,
        Campaign = "Тени Барового",
        SkillProficiencies = [Skill.Perception],
        Abilities = Scores(8, 14, 14, 12, 10, 18, AbilityType.Wisdom, AbilityType.Charisma),
        HitPoints = new() { Current = 31, Max = 38 },
        Armor = [Armor("leather")],
        Coins = new() { Gold = 9, Copper = 30 },
        Spellcasting = new()
        {
            Ability = AbilityType.Charisma,
            RestoresSlotsOnShortRest = true,
            SlotLevels = [new() { Level = 3, Current = 2, Max = 2 }],
            KnownSpellIds = new[] { "eldritch-blast", "hex", "misty-step", "counterspell" }
                .Select(Spell.SrdId).ToList(),
        },
        Weapons =
        [
            new() { Name = "Кинжал", Ability = AbilityType.Dexterity, DamageDice = "1d4", DamageType = DamageType.Piercing, Range = "5 фт", Weight = 1, Description = "Фехтовальное лёгкое оружие." },
        ],
    };

    private static Character Brokk()
    {
        var rage = new Resource { Name = "Ярость", Current = 3, Max = 3, Recharge = RechargeType.OneOnShortRest };

        return new Character
        {
            Id = new("c7e10000-0000-4000-8000-000000000004"),
            Name = "Брокк Железнобокий",
            Species = "Дварф",
            CharacterClass = "Варвар",
            Subclass = "Путь Берсерка",
            Level = 4,
            HitDie = 12,
            Campaign = "Ваншот «Логово гоблинов»",
            Abilities = Scores(17, 13, 16, 8, 12, 10, AbilityType.Strength, AbilityType.Constitution),
            HitPoints = new() { Current = 0, Max = 45 },
            UnarmoredDefenseAbility = AbilityType.Constitution,
            Armor = [Armor("breastplate")],
            Coins = new() { Gold = 3 },
            Resources = [rage],
            SpecialActions =
            [
                new()
                {
                    Name = "Ярость", Icon = "⚒\uFE0E", Kind = ActionKind.BonusAction, ResourceId = rage.Id, EffectMinutes = 10,
                    Description = "Сопротивление дробящему, колющему и рубящему урону, бонус к урону в ближнем бою и преимущество на проверки и спасброски Силы.",
                },
            ],
            Weapons =
            [
                new() { Name = "Секира", DamageDice = "1d12", DamageType = DamageType.Slashing, Range = "5 фт", Weight = 7, Description = "Двуручное тяжёлое оружие." },
                new() { Name = "Ручной топор", DamageDice = "1d6", DamageType = DamageType.Slashing, IsMelee = false, Range = "20/60 фт", Quantity = 2, Weight = 2, Description = "Лёгкое метательное оружие." },
            ],
        };
    }

    private static Character Iva() => new()
    {
        Id = new("c7e10000-0000-4000-8000-000000000005"),
        Name = "Ива Лунный Шаг",
        Species = "Полурослик",
        CharacterClass = "Плут",
        Subclass = "Вор",
        Level = 3,
        HitDie = 8,
        Campaign = "Подземелья Феруна",
        SkillProficiencies = [Skill.Perception],
        Abilities = Scores(8, 17, 12, 13, 12, 14, AbilityType.Dexterity, AbilityType.Intelligence),
        HitPoints = new() { Current = 21, Max = 21 },
        Armor = [Armor("leather")],
        Items =
        [
            new() { Name = "Воровские инструменты", Category = ItemCategory.Tools, Weight = 1 },
            new() { Name = "Стрелы", Category = ItemCategory.Supplies, Weight = 0.05, Quantity = 20 },
        ],
        Coins = new() { Gold = 25 },
        Weapons =
        [
            new() { Name = "Рапира", Ability = AbilityType.Dexterity, DamageDice = "1d8", DamageType = DamageType.Piercing, Range = "5 фт", Weight = 2, Description = "Фехтовальное оружие." },
            new() { Name = "Короткий лук", Ability = AbilityType.Dexterity, DamageDice = "1d6", DamageType = DamageType.Piercing, IsMelee = false, Range = "80/320 фт", Weight = 2, Description = "Дальнобойное двуручное оружие." },
        ],
        Features =
        [
            new() { Name = "Скрытая атака", Description = "Раз в ход дополнительно 2к6 урона, если у атаки есть преимущество или рядом с целью союзник." },
        ],
    };

    private static ArmorPiece Armor(string id) => CreationCatalog.Armor(id).ToPiece();

    private static Abilities Scores(int strength, int dexterity, int constitution, int intelligence, int wisdom, int charisma, params AbilityType[] saves)
    {
        var abilities = new Abilities
        {
            Strength = new() { Score = strength },
            Dexterity = new() { Score = dexterity },
            Constitution = new() { Score = constitution },
            Intelligence = new() { Score = intelligence },
            Wisdom = new() { Score = wisdom },
            Charisma = new() { Score = charisma },
        };
        foreach (var save in saves)
        {
            abilities.Get(save).IsSaveProficient = true;
        }
        return abilities;
    }
}

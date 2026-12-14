using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Tests.Domain;

public class GearTests
{
    private static ArmorPiece Armor(string id) => CreationCatalog.Armor(id).ToPiece();

    private static Character Hero(int dexterity, params ArmorPiece[] armor)
    {
        var hero = TestCharacters.Paladin();
        hero.Abilities.Dexterity.Score = dexterity;
        hero.Armor = [.. armor];
        return hero;
    }

    private static (string, int)[] Parts(Character character) =>
        [.. character.ArmorClassParts().Select(part => (part.Name, part.Value))];

    // --- Класс брони ---

    [Theory]
    [InlineData("leather", 18, 15)]         // лёгкий: 11 + вся Ловкость +4
    [InlineData("breastplate", 18, 16)]     // средний: 14 + Ловкость, но не больше +2
    [InlineData("breastplate", 12, 15)]     // средний: +1 проходит целиком
    [InlineData("breastplate", 8, 13)]      // отрицательная Ловкость вычитается и в среднем
    [InlineData("plate", 18, 18)]           // тяжёлый: Ловкость не идёт в счёт
    [InlineData("plate", 6, 18)]            // и штрафа от неё тоже нет
    public void BodyArmor_LetsDexterityThroughByItsWeight(string armorId, int dexterity, int armorClass)
    {
        Assert.Equal(armorClass, Hero(dexterity, Armor(armorId)).ArmorClass);
    }

    [Fact]
    public void ArmorClass_FollowsDexterityWithoutManualFix()
    {
        var hero = Hero(14, Armor("leather"));
        Assert.Equal(13, hero.ArmorClass);

        Assert.Null(hero.SetAbilityScore(AbilityType.Dexterity, 18));

        Assert.Equal(15, hero.ArmorClass);
        Assert.Equal([("Кожаный доспех", 11), ("Ловкость", 4)], Parts(hero));
    }

    [Fact]
    public void WithoutArmor_IsTenPlusDexterity()
    {
        var hero = Hero(16);

        Assert.Equal(13, hero.ArmorClass);
        Assert.Equal([("Без доспехов", 10), ("Ловкость", 3)], Parts(hero));

        // Нулевое слагаемое не показывается.
        Assert.Equal([("Без доспехов", 10)], Parts(Hero(10)));
    }

    [Fact]
    public void ShieldAndBonusItems_AddOnTop()
    {
        var hero = Hero(10, Armor("chain-mail"), Armor(CreationCatalog.ShieldId),
            new ArmorPiece { Name = "Плащ защиты", Kind = ArmorKind.Bonus, ArmorClass = 1 });

        Assert.Equal(19, hero.ArmorClass);
        Assert.Equal([("Кольчуга", 16), ("Щит", 2), ("Плащ защиты", 1)], Parts(hero));
    }

    [Fact]
    public void OnlyEquippedArmorCounts()
    {
        var hero = Hero(14, Armor("chain-mail"), Armor(CreationCatalog.ShieldId));
        hero.Armor[0].IsEquipped = false;

        Assert.Equal([("Без доспехов", 10), ("Ловкость", 2), ("Щит", 2)], Parts(hero));

        hero.Armor[1].IsEquipped = false;
        Assert.Equal(12, hero.ArmorClass);
    }

    [Fact]
    public void BonusItemNeedingAttunement_WorksOnlyWhenAttuned()
    {
        var ring = new ArmorPiece { Name = "Кольцо защиты", Kind = ArmorKind.Bonus, ArmorClass = 1, RequiresAttunement = true };
        var hero = Hero(10, Armor("plate"), ring);
        Assert.Equal(18, hero.ArmorClass);

        Assert.Null(hero.Attune(ring.Id));
        Assert.Equal(19, hero.ArmorClass);

        Assert.Null(hero.EndAttunement(ring.Id));
        Assert.Equal(18, hero.ArmorClass);
    }

    [Fact]
    public void UnarmoredDefense_AddsSecondAbilityOnlyWithoutArmor()
    {
        var barbarian = Hero(14);
        barbarian.SetUnarmoredDefense(AbilityType.Constitution);    // Телосложение 14: +2

        Assert.Equal([("Защита без доспехов", 10), ("Ловкость", 2), ("Телосложение", 2)], Parts(barbarian));

        // Щит варвару не мешает.
        barbarian.Armor.Add(Armor(CreationCatalog.ShieldId));
        Assert.Equal(16, barbarian.ArmorClass);

        // В доспехе считается доспех.
        barbarian.Armor.Add(Armor("breastplate"));
        Assert.Equal([("Нагрудник", 14), ("Ловкость", 2), ("Щит", 2)], Parts(barbarian));
    }

    [Fact]
    public void MonkDefense_DoesNotWorkWithShield()
    {
        var monk = Hero(16);
        monk.SetUnarmoredDefense(AbilityType.Wisdom);               // Мудрость 12: +1
        Assert.Equal(14, monk.ArmorClass);

        monk.Armor.Add(Armor(CreationCatalog.ShieldId));

        Assert.Equal([("Без доспехов", 10), ("Ловкость", 3), ("Щит", 2)], Parts(monk));
    }

    [Fact]
    public void ActiveEffects_StillAddToComputedArmorClass()
    {
        var hero = Hero(10, Armor("chain-mail"));
        hero.ActiveEffects.Add(new() { Name = "Щит веры", ArmorClassBonus = 2 });

        Assert.Equal(16, hero.BaseArmorClass);
        Assert.Equal(18, hero.ArmorClass);
    }

    // --- Надеть и снять ---

    [Fact]
    public void Equip_SecondBodyArmorTakesOffTheFirst()
    {
        var hero = Hero(14, Armor("chain-mail"));
        var leather = Armor("leather");
        leather.IsEquipped = false;
        hero.Armor.Add(leather);

        Assert.Null(hero.Equip(leather.Id));

        Assert.False(hero.Armor[0].IsEquipped);
        Assert.True(leather.IsEquipped);
        Assert.Equal(13, hero.ArmorClass);
        Assert.Empty(hero.Validate());
    }

    [Fact]
    public void Equip_SecondShieldReplacesFirst_ButBonusItemsStack()
    {
        var first = Armor(CreationCatalog.ShieldId);
        var second = Armor(CreationCatalog.ShieldId);
        second.IsEquipped = false;
        var cloak = new ArmorPiece { Name = "Плащ", Kind = ArmorKind.Bonus, ArmorClass = 1 };
        var bracers = new ArmorPiece { Name = "Наручи", Kind = ArmorKind.Bonus, ArmorClass = 1, IsEquipped = false };
        var hero = Hero(10, first, second, cloak, bracers);

        hero.Equip(second.Id);
        hero.Equip(bracers.Id);

        Assert.False(first.IsEquipped);
        Assert.True(second.IsEquipped);
        Assert.True(cloak.IsEquipped);
        Assert.True(bracers.IsEquipped);
        Assert.Equal(10 + 2 + 1 + 1, hero.ArmorClass);
    }

    [Fact]
    public void WeaponPutAway_IsNotWielded()
    {
        var aldric = DemoCharacters.Aldric();
        var javelin = aldric.Weapons[1];

        Assert.Null(aldric.Unequip(javelin.Id));

        Assert.Equal(["Длинный меч"], aldric.WieldedWeapons().Select(w => w.Name));
        Assert.Equal(2, aldric.Weapons.Count);

        Assert.Null(aldric.Equip(javelin.Id));
        Assert.Equal(2, aldric.WieldedWeapons().Count());
    }

    [Fact]
    public void UnknownItem_IsAnError()
    {
        var hero = Hero(10);
        var nobody = Guid.NewGuid();

        Assert.NotNull(hero.Equip(nobody));
        Assert.NotNull(hero.Unequip(nobody));
        Assert.NotNull(hero.Attune(nobody));
        Assert.NotNull(hero.EndAttunement(nobody));
        Assert.NotNull(hero.SetQuantity(nobody, 2));
    }

    // --- Вес ---

    [Fact]
    public void CarriedWeight_CountsEveryPieceOfEverything()
    {
        var hero = Hero(10, Armor("chain-mail"));                                   // 55
        hero.Weapons = [new() { Name = "Метательное копьё", Weight = 2, Quantity = 6 }];   // 12
        hero.Items =
        [
            new() { Name = "Зелье лечения", Weight = 0.5, Quantity = 3 },           // 1,5
            new() { Name = "Письмо" },                                              // без веса
        ];

        Assert.Equal(68.5, hero.CarriedWeight);
        Assert.Equal(18 * 15, hero.CarryingCapacity);                               // Сила 18

        hero.SetAbilityScore(AbilityType.Strength, 10);
        Assert.Equal(150, hero.CarryingCapacity);
    }

    [Fact]
    public void DemoAldric_MatchesTheGearMockup()
    {
        var aldric = DemoCharacters.Aldric();

        Assert.Equal(18, aldric.ArmorClass);
        Assert.Equal([("Кольчуга", 16), ("Щит", 2)], Parts(aldric));
        Assert.Equal(240, aldric.CarryingCapacity);
        Assert.Equal(0, aldric.AttunedCount);
        Assert.Equal(17, aldric.Coins.Gold);
        Assert.Empty(aldric.Validate());
        Assert.All(DemoCharacters.All(DateTime.UtcNow), character => Assert.Empty(character.Validate()));
    }

    // --- Настройка ---

    [Fact]
    public void Attune_IsLimitedToThreeItems()
    {
        var hero = Hero(10);
        hero.Items = [.. Enumerable.Range(1, 4).Select(n => new Item { Name = $"Кольцо {n}", RequiresAttunement = true })];

        Assert.Null(hero.Attune(hero.Items[0].Id));
        Assert.Null(hero.Attune(hero.Items[1].Id));
        Assert.Null(hero.Attune(hero.Items[2].Id));
        Assert.Null(hero.Attune(hero.Items[2].Id));     // повторная настройка ничего не меняет
        Assert.Equal(3, hero.AttunedCount);

        Assert.NotNull(hero.Attune(hero.Items[3].Id));
        Assert.False(hero.Items[3].IsAttuned);

        Assert.Null(hero.EndAttunement(hero.Items[0].Id));
        Assert.Null(hero.Attune(hero.Items[3].Id));
        Assert.Equal(3, hero.AttunedCount);
        Assert.Empty(hero.Validate());
    }

    [Fact]
    public void Attune_NeedsItemThatAsksForIt()
    {
        var hero = Hero(10);
        hero.Items = [new() { Name = "Верёвка" }];

        Assert.NotNull(hero.Attune(hero.Items[0].Id));
        Assert.Equal(0, hero.AttunedCount);
    }

    [Fact]
    public void AttunementCountsWeaponsArmorAndItemsTogether()
    {
        var hero = Hero(10, new ArmorPiece { Name = "Щит +1", Kind = ArmorKind.Shield, ArmorClass = 3, RequiresAttunement = true });
        hero.Weapons = [new() { Name = "Пламенный меч", RequiresAttunement = true }];
        hero.Items = [new() { Name = "Амулет", RequiresAttunement = true }, new() { Name = "Кольцо", RequiresAttunement = true }];

        Assert.Null(hero.Attune(hero.Armor[0].Id));
        Assert.Null(hero.Attune(hero.Weapons[0].Id));
        Assert.Null(hero.Attune(hero.Items[0].Id));
        Assert.NotNull(hero.Attune(hero.Items[1].Id));
    }

    [Fact]
    public void Validate_RejectsStateTheRulesForbid()
    {
        var twoArmors = Hero(10, Armor("leather"), Armor("plate"));
        Assert.Contains(twoArmors.Validate(), e => e.Contains("один доспех"));

        var twoShields = Hero(10, Armor(CreationCatalog.ShieldId), Armor(CreationCatalog.ShieldId));
        Assert.Contains(twoShields.Validate(), e => e.Contains("один щит"));

        var overAttuned = Hero(10);
        overAttuned.Items = [.. Enumerable.Range(1, 4).Select(n => new Item { Name = $"Кольцо {n}", RequiresAttunement = true, IsAttuned = true })];
        Assert.Contains(overAttuned.Validate(), e => e.Contains("Настроиться"));

        var broken = Hero(10);
        broken.Items = [new() { Name = "Стрелы", Quantity = 0 }, new() { Name = "Камень", Weight = -1 }];
        Assert.Contains(broken.Validate(), e => e.Contains("Количество"));
        Assert.Contains(broken.Validate(), e => e.Contains("Вес"));
    }

    // --- Добавить, изменить, убрать ---

    [Fact]
    public void SaveCarried_AddsEachKindToItsList()
    {
        var hero = Hero(10);
        hero.Weapons = [];

        Assert.Null(hero.SaveCarried(new Weapon { Name = " Булава " }));
        Assert.Null(hero.SaveCarried(new ArmorPiece { Name = "Кольчуга", ArmorClass = 16, Dexterity = DexterityLimit.None }));
        Assert.Null(hero.SaveCarried(new Item { Name = "Зелье лечения", Category = ItemCategory.Potion, Description = " Лечит 2к4 + 2. " }));

        Assert.Equal("Булава", hero.Weapons.Single().Name);
        Assert.Equal(16, hero.ArmorClass);
        Assert.Equal("Лечит 2к4 + 2.", hero.Items.Single().Description);
        Assert.Equal(3, hero.CarriedItems().Count());
        Assert.Empty(hero.Validate());
    }

    [Fact]
    public void SaveCarried_ReplacesItemInPlace()
    {
        var hero = Hero(10);
        hero.Items = [new() { Name = "Факел", Quantity = 4 }, new() { Name = "Верёвка" }];
        var torch = hero.Items[0];

        Assert.Null(hero.SaveCarried(new Item { Id = torch.Id, Name = "Факел смоляной", Quantity = 2, Weight = 1 }));

        Assert.Equal(["Факел смоляной", "Верёвка"], hero.Items.Select(i => i.Name));
        Assert.Equal(2, hero.Items[0].TotalWeight);
    }

    [Theory]
    [InlineData(" ", 1, 0)]
    [InlineData("Стрелы", 0, 0)]
    [InlineData("Камень", 1, -2)]
    public void SaveCarried_RejectsBrokenItem(string name, int quantity, double weight)
    {
        var hero = Hero(10);

        Assert.NotNull(hero.SaveCarried(new Item { Name = name, Quantity = quantity, Weight = weight }));
        Assert.Empty(hero.Items);
    }

    [Fact]
    public void SaveCarried_RejectsArmorClassOutOfRangeAndKindSwap()
    {
        var hero = Hero(10);
        hero.Items = [new() { Name = "Щит-сувенир" }];

        Assert.NotNull(hero.SaveCarried(new ArmorPiece { Name = "Чудо-латы", ArmorClass = 31 }));
        Assert.NotNull(hero.SaveCarried(new ArmorPiece { Id = hero.Items[0].Id, Name = "Щит", Kind = ArmorKind.Shield, ArmorClass = 2 }));
        Assert.Empty(hero.Armor);
    }

    [Fact]
    public void SaveCarried_NewWornArmorTakesOffTheOld()
    {
        var hero = Hero(14, Armor("chain-mail"));

        Assert.Null(hero.SaveCarried(Armor("studded-leather")));

        Assert.False(hero.Armor[0].IsEquipped);
        Assert.Equal(14, hero.ArmorClass);
        Assert.Empty(hero.Validate());
    }

    [Fact]
    public void SaveCarried_CannotSmuggleAttunementPastTheLimit()
    {
        var hero = Hero(10);
        hero.Items = [.. Enumerable.Range(1, 3).Select(n => new Item { Name = $"Кольцо {n}", RequiresAttunement = true, IsAttuned = true })];

        Assert.Null(hero.SaveCarried(new Item { Name = "Четвёртое", RequiresAttunement = true, IsAttuned = true }));
        Assert.False(hero.Items[3].IsAttuned);

        // Правка настроенного предмета настройку сохраняет, а снятая отметка «нужна настройка» её снимает.
        var first = hero.Items[0];
        Assert.Null(hero.SaveCarried(new Item { Id = first.Id, Name = "Кольцо силы", RequiresAttunement = true }));
        Assert.True(hero.Items[0].IsAttuned);

        Assert.Null(hero.SaveCarried(new Item { Id = first.Id, Name = "Кольцо силы" }));
        Assert.False(hero.Items[0].IsAttuned);
        Assert.Equal(2, hero.AttunedCount);
    }

    [Fact]
    public void RemoveCarried_AndSetQuantity()
    {
        var aldric = DemoCharacters.Aldric();
        var potion = aldric.Items.Single(i => i.Name == "Зелье лечения");
        var shield = aldric.Armor.Single(a => a.Kind == ArmorKind.Shield);

        Assert.Null(aldric.SetQuantity(potion.Id, 1));
        Assert.Equal(1, potion.Quantity);
        Assert.NotNull(aldric.SetQuantity(potion.Id, 0));
        Assert.Equal(1, potion.Quantity);

        aldric.RemoveCarried(potion.Id);
        aldric.RemoveCarried(shield.Id);
        aldric.RemoveCarried(aldric.Weapons[0].Id);

        Assert.DoesNotContain(aldric.Items, i => i.Id == potion.Id);
        Assert.Equal(16, aldric.ArmorClass);
        Assert.Equal(["Метательное копьё"], aldric.Weapons.Select(w => w.Name));
    }

    [Fact]
    public void SetCoins_RejectsNegative()
    {
        var hero = Hero(10);

        Assert.Null(hero.SetCoins(1, 20, 5, 30));
        Assert.Equal((1, 20, 5, 30), (hero.Coins.Platinum, hero.Coins.Gold, hero.Coins.Silver, hero.Coins.Copper));

        Assert.NotNull(hero.SetCoins(0, -1, 0, 0));
        Assert.Equal(20, hero.Coins.Gold);
    }

    // --- Справочник ---

    [Fact]
    public void ArmorTable_MatchesTheRulebook()
    {
        Assert.Equal(13, CreationCatalog.Armors.Count);
        Assert.Equal(CreationCatalog.Armors.Count, CreationCatalog.Armors.Select(a => a.Id).Distinct().Count());
        Assert.Single(CreationCatalog.Armors, a => a.Kind == ArmorKind.Shield);

        var plate = CreationCatalog.Armor("plate").ToPiece();
        Assert.Equal((18, DexterityLimit.None, 65.0, true), (plate.ArmorClass, plate.Dexterity, plate.Weight, plate.HasStealthDisadvantage));
        Assert.Contains("Сила 15", plate.Description);
        Assert.True(plate.IsEquipped);

        var leather = CreationCatalog.Armor("leather").ToPiece();
        Assert.Equal((11, DexterityLimit.Full, 10.0, false, ""), (leather.ArmorClass, leather.Dexterity, leather.Weight, leather.HasStealthDisadvantage, leather.Description));

        Assert.All(CreationCatalog.Weapons.Where(w => w.Id != "sling"), w => Assert.True(w.Weight > 0, w.Name));
    }
}

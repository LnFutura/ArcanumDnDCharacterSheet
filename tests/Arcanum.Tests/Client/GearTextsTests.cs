using Arcanum.Client.Components;
using Arcanum.Domain;
using Arcanum.Domain.Creation;
using Arcanum.Tests.Domain;

namespace Arcanum.Tests.Client;

public class GearTextsTests
{
    [Theory]
    [InlineData(3, "3")]
    [InlineData(0.5, "0,5")]
    [InlineData(58.5, "58,5")]
    [InlineData(0.05, "0,05")]
    [InlineData(1.0000000000000002, "1")]   // 20 стрел по 0,05: сумма не должна показать хвост
    public void Pounds_UsesCommaAndDropsZeros(double weight, string expected)
    {
        Assert.Equal(expected, GearTexts.Pounds(weight));
    }

    [Theory]
    [InlineData("", 0.0)]
    [InlineData(" 2 ", 2.0)]
    [InlineData("0,5", 0.5)]
    [InlineData("0.5", 0.5)]
    public void ParsePounds_AcceptsCommaAndDot(string text, double expected)
    {
        Assert.Equal(expected, GearTexts.ParsePounds(text));
    }

    [Theory]
    [InlineData("тяжело")]
    [InlineData("1 2")]
    [InlineData("-3")]
    [InlineData("1e3")]
    public void ParsePounds_RejectsEverythingElse(string text)
    {
        Assert.Null(GearTexts.ParsePounds(text));
    }

    [Fact]
    public void Summary_TellsTheMainThingAboutEachKind()
    {
        var aldric = DemoCharacters.Aldric();

        Assert.Equal("1к8+3 рубящий · 5 фт · 3 фнт", GearTexts.Summary(aldric, aldric.Weapons[0]));
        Assert.Equal("1к6+3 колющий · 30/120 фт · 2 фнт за штуку", GearTexts.Summary(aldric, aldric.Weapons[1]));
        Assert.Equal("тяжёлый доспех · помеха к Скрытности · 55 фнт", GearTexts.Summary(aldric, aldric.Armor[0]));
        Assert.Equal("во второй руке · 6 фнт", GearTexts.Summary(aldric, aldric.Armor[1]));
        Assert.Equal("0,5 фнт за штуку", GearTexts.Summary(aldric, aldric.Items.Single(i => i.Name == "Зелье лечения")));
        Assert.Equal("вес не учитывается", GearTexts.Summary(aldric, aldric.Items.Single(i => i.Name == "Письмо настоятеля")));

        aldric.Armor[1].IsEquipped = false;
        Assert.Equal("щит · 6 фнт", GearTexts.Summary(aldric, aldric.Armor[1]));
        Assert.Equal("средний доспех · 20 фнт", GearTexts.Summary(aldric, CreationCatalog.Armor("breastplate").ToPiece()));
        Assert.Equal("лёгкий доспех · помеха к Скрытности · 8 фнт", GearTexts.Summary(aldric, CreationCatalog.Armor("padded").ToPiece()));

        // У оружия и доспеха без веса о весе просто не говорится.
        Assert.Equal("прибавка к классу брони", GearTexts.Summary(aldric, new ArmorPiece { Name = "Кольцо", Kind = ArmorKind.Bonus, ArmorClass = 1 }));
        Assert.Equal("1к4 дробящий", GearTexts.Summary(aldric, new Weapon { Name = "Камень", DamageDice = "1d4", DamageType = DamageType.Bludgeoning, Ability = AbilityType.Dexterity }));
    }

    [Fact]
    public void WornStat_ShowsArmorClassAttackOrCount()
    {
        var aldric = DemoCharacters.Aldric();

        Assert.Equal(("16", "КБ"), GearTexts.WornStat(aldric, aldric.Armor[0]));
        Assert.Equal(("+2", "КБ"), GearTexts.WornStat(aldric, aldric.Armor[1]));
        Assert.Equal(("+6", "атака"), GearTexts.WornStat(aldric, aldric.Weapons[0]));
        Assert.Equal(("×6", "штук"), GearTexts.WornStat(aldric, aldric.Weapons[1]));
        Assert.Null(GearTexts.WornStat(aldric, aldric.Items[0]));

        aldric.Weapons[1].Quantity = 3;
        Assert.Equal(("×3", "штуки"), GearTexts.WornStat(aldric, aldric.Weapons[1]));
    }

    [Fact]
    public void ArmorClassLine_ListsPartsAndSubtractsNegativeOnes()
    {
        var aldric = DemoCharacters.Aldric();
        Assert.Equal("кольчуга 16 + щит 2", GearTexts.ArmorClassLine(aldric));

        aldric.ActiveEffects.Add(new() { Name = "Щит веры", ArmorClassBonus = 2 });
        Assert.Equal("кольчуга 16 + щит 2 + эффекты 2", GearTexts.ArmorClassLine(aldric));

        var clumsy = TestCharacters.Paladin();
        clumsy.Abilities.Dexterity.Score = 8;
        clumsy.Armor = [CreationCatalog.Armor("leather").ToPiece()];
        Assert.Equal("кожаный доспех 11 − ловкость 1", GearTexts.ArmorClassLine(clumsy));
        Assert.Equal(10, clumsy.ArmorClass);
    }

    [Fact]
    public void Icon_FollowsKindOfItem()
    {
        Assert.Equal(GearIconKind.Melee, GearTexts.Icon(new Weapon()));
        Assert.Equal(GearIconKind.Ranged, GearTexts.Icon(new Weapon { IsMelee = false }));
        Assert.Equal(GearIconKind.Armor, GearTexts.Icon(new ArmorPiece()));
        Assert.Equal(GearIconKind.Shield, GearTexts.Icon(new ArmorPiece { Kind = ArmorKind.Shield }));
        Assert.Equal(GearIconKind.Trinket, GearTexts.Icon(new ArmorPiece { Kind = ArmorKind.Bonus }));
        Assert.Equal(GearIconKind.Potion, GearTexts.Icon(new Item { Category = ItemCategory.Potion }));
        Assert.Equal(GearIconKind.Gear, GearTexts.Icon(new Item()));
    }

    [Fact]
    public void EveryCategoryHasTitles()
    {
        foreach (var category in Enum.GetValues<ItemCategory>())
        {
            Assert.NotEmpty(GearTexts.Group(category));
            Assert.NotEmpty(GearTexts.Category(category));
            Assert.Contains(category, GearTexts.BackpackOrder);
        }
    }
}

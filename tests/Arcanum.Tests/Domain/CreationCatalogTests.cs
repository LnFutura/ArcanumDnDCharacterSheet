using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Tests.Domain;

/// <summary>Справочник сверяется с SRD 5.2.1: числа в проверках взяты из его таблиц.</summary>
public class CreationCatalogTests
{
    [Fact]
    public void Catalog_HasWholeSrd()
    {
        Assert.Equal(12, CreationCatalog.Classes.Count);
        Assert.Equal(9, CreationCatalog.Species.Count);
        Assert.Equal(4, CreationCatalog.Backgrounds.Count);
        Assert.Equal(4, CreationCatalog.OriginFeats.Count);
        Assert.Equal(38, CreationCatalog.Weapons.Count);
        Assert.Equal(9, CreationCatalog.Languages.Count);
        Assert.Equal(9, CreationCatalog.Alignments.Count);

        Assert.Equal(12, CreationCatalog.Classes.Select(c => c.Id).Distinct().Count());
        Assert.Equal(9, CreationCatalog.Species.Select(s => s.Id).Distinct().Count());
        Assert.Equal(38, CreationCatalog.Weapons.Select(w => w.Id).Distinct().Count());
        Assert.Equal(38, CreationCatalog.Weapons.Select(w => w.Name).Distinct().Count());
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(11, 3)]
    [InlineData(12, 4)]
    [InlineData(13, 5)]
    [InlineData(14, 7)]
    [InlineData(15, 9)]
    public void PointCost_MatchesTable(int score, int cost)
    {
        Assert.Equal(cost, CreationCatalog.PointCost(score));
    }

    [Fact]
    public void StandardArray_CostsWholeBudget()
    {
        Assert.Equal(CreationCatalog.PointBudget, CreationCatalog.StandardArray.Sum(CreationCatalog.PointCost));
    }

    [Fact]
    public void EveryClass_IsConsistent()
    {
        foreach (var cls in CreationCatalog.Classes)
        {
            // Строка таблицы «Стандартный набор по классам» — это тот же набор в другом порядке.
            Assert.Equal(CreationCatalog.StandardArray.Order(), cls.RecommendedScores.Order());
            Assert.Equal(2, cls.SavingThrows.Distinct().Count());
            Assert.NotEmpty(cls.PrimaryAbilities);
            Assert.True(cls.SkillOptions.Length == 0 || cls.SkillOptions.Distinct().Count() > cls.SkillCount, cls.Name);
            Assert.True(cls.GoldInsteadOfKit > 0, cls.Name);
            Assert.NotEmpty(cls.Kits);

            foreach (var kit in cls.Kits)
            {
                // Describe находит в справочнике каждое оружие и доспех набора и упал бы на опечатке.
                Assert.EndsWith(" зм", kit.Describe());
                Assert.All(kit.Weapons, w => Assert.True(cls.IsProficientWith(CreationCatalog.Weapon(w.WeaponId)), $"{cls.Name}: {w.WeaponId}"));
            }

            Assert.Equal(cls.SpellcastingAbility is not null, cls.SpellSlots > 0);
            Assert.Equal(cls.SpellcastingAbility is not null, cls.PreparedSpells > 0);
        }
    }

    [Theory]
    [InlineData("barbarian", 12, 2, 2, 0)]
    [InlineData("bard", 8, 3, 0, 2)]
    [InlineData("cleric", 8, 2, 0, 2)]
    [InlineData("druid", 8, 2, 0, 2)]
    [InlineData("fighter", 10, 2, 3, 0)]
    [InlineData("monk", 8, 2, 0, 0)]
    [InlineData("paladin", 10, 2, 2, 2)]
    [InlineData("ranger", 10, 3, 2, 2)]
    [InlineData("rogue", 8, 4, 2, 0)]
    [InlineData("sorcerer", 6, 2, 0, 2)]
    [InlineData("warlock", 8, 2, 0, 1)]
    [InlineData("wizard", 6, 2, 0, 2)]
    public void Class_MatchesCoreTraits(string id, int hitDie, int skills, int masteries, int slots)
    {
        var cls = CreationCatalog.FindClass(id)!;

        Assert.Equal(hitDie, cls.HitDie);
        Assert.Equal(skills, cls.SkillCount);
        Assert.Equal(masteries, cls.WeaponMasteryCount);
        Assert.Equal(slots, cls.SpellSlots);
    }

    [Fact]
    public void KitDescription_ReadsLikeTheBook()
    {
        Assert.Equal(
            "Кольчуга, Щит, Длинный меч, 6 метательных копий, Священный символ, Набор священника, 9 зм",
            CreationCatalog.FindClass("paladin")!.Kits[0].Describe());
        Assert.Equal(2, CreationCatalog.FindClass("fighter")!.Kits.Length);
    }

    [Theory]
    [InlineData("rogue", "rapier", true)]        // воинское фехтовальное
    [InlineData("rogue", "shortsword", true)]
    [InlineData("rogue", "longsword", false)]
    [InlineData("monk", "shortsword", true)]     // воинское лёгкое
    [InlineData("monk", "rapier", false)]        // фехтовальное, но не лёгкое
    [InlineData("monk", "hand-crossbow", true)]
    [InlineData("wizard", "dagger", true)]       // простым владеют все
    [InlineData("wizard", "longsword", false)]
    [InlineData("fighter", "heavy-crossbow", true)]
    public void WeaponProficiency_FollowsClassTraining(string classId, string weaponId, bool expected)
    {
        Assert.Equal(expected, CreationCatalog.FindClass(classId)!.IsProficientWith(CreationCatalog.Weapon(weaponId)));
    }

    [Theory]
    [InlineData("barbarian", "greataxe", true)]
    [InlineData("barbarian", "longbow", false)]   // у варвара только рукопашное
    [InlineData("fighter", "longbow", true)]
    [InlineData("rogue", "dagger", true)]
    [InlineData("rogue", "shortbow", true)]
    [InlineData("rogue", "greatsword", false)]    // не владеет
    [InlineData("wizard", "dagger", false)]       // нет умения «Мастерство оружия»
    public void WeaponMastery_FollowsClassRules(string classId, string weaponId, bool expected)
    {
        Assert.Equal(expected, CreationCatalog.FindClass(classId)!.CanMaster(CreationCatalog.Weapon(weaponId)));
    }

    [Fact]
    public void Weapons_HaveRangesAndDice()
    {
        foreach (var weapon in CreationCatalog.Weapons)
        {
            bool needsRange = weapon.IsRanged || weapon.Has(WeaponProperty.Thrown);
            Assert.Equal(needsRange, weapon.Range > 0 && weapon.LongRange > weapon.Range);
            Assert.Equal(weapon.Has(WeaponProperty.Versatile), weapon.VersatileDice is not null);
            Assert.Equal(weapon.IsRanged && !weapon.Has(WeaponProperty.Thrown), weapon.Has(WeaponProperty.Ammunition));
        }
    }

    [Fact]
    public void Weapon_DescribesItself()
    {
        var dagger = CreationCatalog.Weapon("dagger");
        Assert.Equal("5 фт, бросок 20/60 фт", dagger.RangeText);
        Assert.Equal("Фехтовальное, лёгкое, метательное. В запасе: 2.", dagger.Describe(hasMastery: false, count: 2));
        Assert.StartsWith("Фехтовальное, лёгкое, метательное. Мастерство «Надрез»: ", dagger.Describe(hasMastery: true));

        Assert.Equal("150/600 фт", CreationCatalog.Weapon("longbow").RangeText);
        Assert.Equal("10 фт", CreationCatalog.Weapon("glaive").RangeText);
        Assert.Equal("Универсальное (1d10 двумя руками).", CreationCatalog.Weapon("longsword").Describe(hasMastery: false));
        Assert.Equal("", CreationCatalog.Weapon("mace").Describe(hasMastery: false));
    }

    [Theory]
    [InlineData("rapier", 10, 16, AbilityType.Dexterity)]      // фехтовальное: лучшая из двух
    [InlineData("rapier", 16, 10, AbilityType.Strength)]
    [InlineData("rapier", 14, 14, AbilityType.Strength)]       // поровну: как у обычного рукопашного
    [InlineData("longsword", 8, 18, AbilityType.Strength)]     // не фехтовальное: только Сила
    [InlineData("javelin", 8, 18, AbilityType.Strength)]       // метательное рукопашное бросают Силой
    [InlineData("longbow", 18, 8, AbilityType.Dexterity)]
    [InlineData("dart", 16, 10, AbilityType.Strength)]         // дальнобойное, но фехтовальное
    public void Weapon_PicksAttackAbility(string weaponId, int strength, int dexterity, AbilityType expected)
    {
        var abilities = new Abilities { Strength = new() { Score = strength }, Dexterity = new() { Score = dexterity } };
        Assert.Equal(expected, CreationCatalog.Weapon(weaponId).AbilityFor(abilities));
    }

    [Fact]
    public void Species_MatchSrd()
    {
        foreach (var species in CreationCatalog.Species)
        {
            Assert.Equal(species.LineageLabel is not null, species.Lineages.Length > 0);
            Assert.Equal(species.Lineages.Length, species.Lineages.Select(l => l.Id).Distinct().Count());
            Assert.NotEmpty(species.Traits);
        }

        Assert.Equal(35, CreationCatalog.FindSpecies("goliath")!.Speed);
        Assert.Equal(10, CreationCatalog.FindSpecies("dragonborn")!.Lineages.Length);
        Assert.Equal(DamageType.Poison, CreationCatalog.FindSpecies("dwarf")!.Resistance);
        Assert.Equal(1, CreationCatalog.FindSpecies("dwarf")!.HitPointsPerLevel);
        Assert.Equal(35, CreationCatalog.FindSpecies("elf")!.Lineages.Single(l => l.Id == "wood-elf").Speed);
        Assert.Equal(DamageType.Necrotic, CreationCatalog.FindSpecies("tiefling")!.Lineages.Single(l => l.Id == "chthonic").Resistance);
        Assert.True(CreationCatalog.FindSpecies("human")!.GainsInspirationOnLongRest);
        Assert.Empty(CreationCatalog.FindSpecies("human")!.SkillChoice!.Options);
        Assert.Equal([Skill.Insight, Skill.Perception, Skill.Survival], CreationCatalog.FindSpecies("elf")!.SkillChoice!.Options);
    }

    [Fact]
    public void Backgrounds_MatchSrd()
    {
        foreach (var background in CreationCatalog.Backgrounds)
        {
            Assert.Equal(3, background.Abilities.Distinct().Count());
            Assert.Equal(2, background.Skills.Distinct().Count());
            Assert.NotEqual("", CreationCatalog.FeatDescription(background.Feat));
            Assert.NotNull(background.Kit);
        }

        var criminal = CreationCatalog.FindBackground("criminal")!;
        Assert.Equal([AbilityType.Dexterity, AbilityType.Constitution, AbilityType.Intelligence], criminal.Abilities);
        Assert.Equal([Skill.SleightOfHand, Skill.Stealth], criminal.Skills);
        Assert.Equal(16, criminal.Kit!.Gold);
        Assert.Equal("", CreationCatalog.FeatDescription("Везунчик"));
    }
}

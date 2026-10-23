using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class CharacterCombatTests
{
    private static Character WithFire(DamageRelation relation)
    {
        var character = TestCharacters.Paladin();
        character.Defenses = [new() { DamageType = DamageType.Fire, Relation = relation }];
        return character;
    }

    [Theory]
    [InlineData(10, 39)]  // сопротивление: 5 урона
    [InlineData(7, 41)]   // округление вниз: 3 урона
    public void TakeDamage_ResistanceHalvesRoundingDown(int damage, int expectedHp)
    {
        var character = TestCharacters.Paladin();
        character.TakeDamage(damage, DamageType.Fire);
        Assert.Equal(expectedHp, character.HitPoints.Current);
    }

    [Fact]
    public void TakeDamage_ImmunityIgnoresDamage()
    {
        var character = WithFire(DamageRelation.Immune);
        character.TakeDamage(100, DamageType.Fire);
        Assert.Equal(44, character.HitPoints.Current);
    }

    [Fact]
    public void TakeDamage_VulnerabilityDoublesDamage()
    {
        var character = WithFire(DamageRelation.Vulnerable);
        character.TakeDamage(10, DamageType.Fire);
        Assert.Equal(24, character.HitPoints.Current);
    }

    [Fact]
    public void TakeDamage_TypeWithoutDefenseIsNormal()
    {
        var character = TestCharacters.Paladin();
        character.TakeDamage(10, DamageType.Cold);
        Assert.Equal(34, character.HitPoints.Current);
    }

    [Fact]
    public void TakeDamage_WithoutTypeIsNormal()
    {
        var character = TestCharacters.Paladin();
        character.TakeDamage(10);
        Assert.Equal(34, character.HitPoints.Current);
    }

    [Fact]
    public void Heal_FromZeroResetsDeathSaves()
    {
        var character = TestCharacters.Paladin();
        character.HitPoints.Current = 0;
        character.DeathSaves.Set(2, 1);

        character.Heal(5);

        Assert.Equal(5, character.HitPoints.Current);
        Assert.Equal(0, character.DeathSaves.Successes);
        Assert.Equal(0, character.DeathSaves.Failures);
    }

    [Fact]
    public void Heal_WhenConsciousKeepsDeathSaves()
    {
        var character = TestCharacters.Paladin();
        character.HitPoints.Current = 10;
        character.DeathSaves.Set(1, 0);

        character.Heal(5);

        Assert.Equal(1, character.DeathSaves.Successes);
    }

    [Fact]
    public void LongRest_RestoresEverything()
    {
        var character = TestCharacters.Paladin();
        character.HitPoints.Current = 10;
        character.HitPoints.Temp = 3;
        character.Spellcasting!.SlotLevels[0].Current = 0;
        character.Spellcasting.SlotLevels[1].Current = 1;
        character.Resources.ForEach(r => r.Current = 0);
        character.Concentration.Start(TestCharacters.Bless);
        character.DeathSaves.Set(1, 1);

        character.LongRest();

        Assert.Equal(44, character.HitPoints.Current);
        Assert.Equal(0, character.HitPoints.Temp);
        Assert.All(character.Spellcasting.SlotLevels, s => Assert.Equal(s.Max, s.Current));
        Assert.All(character.Resources, r => Assert.Equal(r.Max, r.Current));
        Assert.False(character.Concentration.IsActive);
        Assert.Null(character.Concentration.SpellId);
        Assert.Equal(0, character.DeathSaves.Successes);
        Assert.Equal(0, character.DeathSaves.Failures);
    }

    [Fact]
    public void ShortRest_RestoresOnlyShortRestResources()
    {
        var character = TestCharacters.Paladin();
        character.Resources.ForEach(r => r.Current = 0);
        character.Spellcasting!.SlotLevels.ForEach(s => s.Current = 0);

        character.ShortRest();

        Assert.All(character.Resources.Where(r => r.Recharge == RechargeType.ShortRest), r => Assert.Equal(r.Max, r.Current));
        Assert.All(character.Resources.Where(r => r.Recharge == RechargeType.LongRest), r => Assert.Equal(0, r.Current));
        Assert.All(character.Spellcasting.SlotLevels, s => Assert.Equal(0, s.Current));
    }

    [Fact]
    public void Resource_FindsById()
    {
        var character = TestCharacters.Paladin();
        var layOnHands = character.Resources[0];
        Assert.Same(layOnHands, character.Resource(layOnHands.Id));
        Assert.Null(character.Resource(Guid.NewGuid()));
    }
}

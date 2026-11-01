using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class DamageOutcomeTests
{
    private static Character Hero(int current = 47, int max = 58, int temp = 5) => new()
    {
        Name = "Герой",
        HitPoints = new() { Current = current, Max = max, Temp = temp },
        Defenses =
        [
            new() { DamageType = DamageType.Fire, Relation = DamageRelation.Resist },
            new() { DamageType = DamageType.Poison, Relation = DamageRelation.Immune },
            new() { DamageType = DamageType.Cold, Relation = DamageRelation.Vulnerable },
        ],
    };

    private static Character Concentrating(int current = 47, int max = 58, int temp = 5)
    {
        var hero = Hero(current, max, temp);
        var spellId = Guid.NewGuid();
        hero.Concentration.Start(spellId);
        hero.ActiveEffects.Add(new() { Name = "Щит веры", SourceId = spellId, IsConcentration = true, ArmorClassBonus = 2 });
        return hero;
    }

    [Fact]
    public void Preview_DoesNotChangeCharacter()
    {
        var hero = Concentrating();

        hero.PreviewDamage(100, DamageType.Cold);

        Assert.Equal(47, hero.HitPoints.Current);
        Assert.Equal(5, hero.HitPoints.Temp);
        Assert.Equal(0, hero.DeathSaves.Failures);
        Assert.True(hero.Concentration.IsActive);
    }

    [Theory]
    [InlineData(10, DamageType.Slashing)]
    [InlineData(10, DamageType.Fire)]
    [InlineData(99, DamageType.Cold)]
    public void TakeDamage_ReturnsSameOutcomeAsPreview(int amount, DamageType type)
    {
        var hero = Hero();
        var preview = hero.PreviewDamage(amount, type);

        var applied = hero.TakeDamage(amount, type);

        Assert.Equal(preview, applied);
        Assert.Equal(applied.HitPointsAfter, hero.HitPoints.Current);
        Assert.Equal(applied.TempAfter, hero.HitPoints.Temp);
    }

    [Theory]
    [InlineData(10, DamageType.Fire, 5, DamageRelation.Resist, 5, 47, 0)]       // половина уходит во временные
    [InlineData(7, DamageType.Fire, 3, DamageRelation.Resist, 3, 47, 2)]        // округление вниз
    [InlineData(1, DamageType.Fire, 0, DamageRelation.Resist, 0, 47, 5)]        // 1 при сопротивлении даёт 0
    [InlineData(10, DamageType.Poison, 0, DamageRelation.Immune, 0, 47, 5)]
    [InlineData(10, DamageType.Cold, 20, DamageRelation.Vulnerable, 5, 32, 0)]
    public void Preview_AppliesDefenseThenTempHitPoints(
        int amount, DamageType type, int taken, DamageRelation relation, int absorbed, int hpAfter, int tempAfter)
    {
        var outcome = Hero().PreviewDamage(amount, type);

        Assert.Equal(taken, outcome.Taken);
        Assert.Equal(relation, outcome.Relation);
        Assert.Equal(absorbed, outcome.AbsorbedByTemp);
        Assert.Equal(hpAfter, outcome.HitPointsAfter);
        Assert.Equal(tempAfter, outcome.TempAfter);
    }

    [Fact]
    public void Preview_WithoutTypeOrDefenseHasNoRelation()
    {
        Assert.Null(Hero().PreviewDamage(10).Relation);
        Assert.Null(Hero().PreviewDamage(10, DamageType.Slashing).Relation);
    }

    // Пример из SRD 5.2: максимум 12, текущих 6, урон 18 — остаток 12 равен максимуму.
    [Theory]
    [InlineData(18, true)]
    [InlineData(17, false)]
    public void MassiveDamage_KillsWhenRemainderReachesMaximum(int amount, bool dies)
    {
        var hero = Hero(current: 6, max: 12, temp: 0);

        var outcome = hero.TakeDamage(amount);

        Assert.Equal(dies, outcome.IsFatal);
        Assert.Equal(dies, hero.IsDead);
        Assert.Equal(0, hero.HitPoints.Current);
    }

    [Theory]
    [InlineData(23, true)]   // 5 поглощено, остаток после 6 хитов равен 12
    [InlineData(22, false)]
    public void MassiveDamage_CountsOnlyDamageAfterTempHitPoints(int amount, bool dies)
    {
        var hero = Hero(current: 6, max: 12, temp: 5);
        Assert.Equal(dies, hero.TakeDamage(amount).IsFatal);
    }

    [Fact]
    public void DamageAtZero_AddsOneFailure()
    {
        var hero = Hero(current: 0, temp: 0);

        var outcome = hero.TakeDamage(3);

        Assert.Equal(1, outcome.DeathFailures);
        Assert.Equal(1, hero.DeathSaves.Failures);
        Assert.False(hero.IsDead);
    }

    [Fact]
    public void CriticalAtZero_AddsTwoFailures()
    {
        var hero = Hero(current: 0, temp: 0);

        hero.TakeDamage(3, isCritical: true);

        Assert.Equal(2, hero.DeathSaves.Failures);
    }

    [Fact]
    public void CriticalAboveZero_AddsNoFailures()
    {
        var hero = Hero();

        hero.TakeDamage(3, isCritical: true);

        Assert.Equal(0, hero.DeathSaves.Failures);
    }

    [Fact]
    public void DamageAtZero_ImmunityAddsNoFailure()
    {
        var hero = Hero(current: 0, temp: 0);

        hero.TakeDamage(10, DamageType.Poison);

        Assert.Equal(0, hero.DeathSaves.Failures);
    }

    [Fact]
    public void DamageAtZero_AbsorbedByTempStillAddsFailure()
    {
        var hero = Hero(current: 0, temp: 7);

        hero.TakeDamage(3);

        Assert.Equal(4, hero.HitPoints.Temp);
        Assert.Equal(1, hero.DeathSaves.Failures);
    }

    [Theory]
    [InlineData(58, true)]
    [InlineData(57, false)]
    public void DamageAtZero_KillsWhenItReachesMaximum(int amount, bool dies)
    {
        var hero = Hero(current: 0, temp: 0);
        Assert.Equal(dies, hero.TakeDamage(amount).IsFatal);
        Assert.Equal(dies, hero.IsDead);
    }

    [Fact]
    public void DamageAtZero_MaximumCountsAfterTempHitPoints()
    {
        var hero = Hero(current: 0, max: 12, temp: 10);

        var outcome = hero.TakeDamage(15);

        Assert.False(outcome.IsFatal);
        Assert.Equal(1, hero.DeathSaves.Failures);
    }

    [Fact]
    public void DamageAtZero_EndsStabilityAndRestartsCount()
    {
        var hero = Hero(current: 0, temp: 0);
        hero.DeathSaves.Set(3, 0);
        Assert.True(hero.DeathSaves.IsStable);

        hero.TakeDamage(1);

        Assert.False(hero.DeathSaves.IsStable);
        Assert.Equal(0, hero.DeathSaves.Successes);
        Assert.Equal(1, hero.DeathSaves.Failures);
    }

    [Fact]
    public void ThreeFailures_MeanDeath()
    {
        var hero = Hero(current: 0, temp: 0);

        hero.TakeDamage(1);
        hero.TakeDamage(1);
        Assert.False(hero.IsDead);

        hero.TakeDamage(1);
        Assert.True(hero.IsDead);
    }

    [Fact]
    public void Dead_IsNotHealedAndRevivesOnlyExplicitly()
    {
        var hero = Hero(current: 0, temp: 0);
        hero.DeathSaves.MarkDead();

        Assert.Equal(0, hero.PreviewHeal(10));
        Assert.Equal(0, hero.Heal(10));
        Assert.Equal(0, hero.HitPoints.Current);
        Assert.True(hero.IsDead);

        hero.Revive();

        Assert.False(hero.IsDead);
        Assert.Equal(1, hero.HitPoints.Current);
        Assert.Equal(0, hero.DeathSaves.Failures);
    }

    [Fact]
    public void Revive_DoesNothingForTheLiving()
    {
        var hero = Hero();
        hero.Revive();
        Assert.Equal(47, hero.HitPoints.Current);
    }

    [Fact]
    public void Heal_ReturnsWhatWasGainedAndResetsSavesFromZero()
    {
        var hero = Hero(current: 0, temp: 0);
        hero.DeathSaves.Set(1, 2);

        Assert.Equal(4, hero.PreviewHeal(4));
        Assert.Equal(4, hero.Heal(4));

        Assert.Equal(4, hero.HitPoints.Current);
        Assert.Equal(0, hero.DeathSaves.Failures);
        Assert.Equal(54, hero.Heal(1000));
        Assert.Equal(58, hero.HitPoints.Current);
        Assert.Equal(0, hero.Heal(5));
    }

    [Theory]
    [InlineData(30, 15)]
    [InlineData(21, 10)]   // половина 10 с округлением вниз
    [InlineData(5, 10)]    // меньше 10 не бывает
    public void Concentration_DcIsHalfOfDamage(int amount, int dc)
    {
        Assert.Equal(dc, Concentrating(temp: 0).PreviewDamage(amount).ConcentrationDc);
    }

    [Fact]
    public void Concentration_DcIsCappedAtThirty()
    {
        var hero = Concentrating(current: 500, max: 500, temp: 0);
        Assert.Equal(30, hero.PreviewDamage(100).ConcentrationDc);
    }

    [Fact]
    public void Concentration_DcCountsDamageAfterDefenses()
    {
        var hero = Concentrating(current: 90, max: 90, temp: 0);
        Assert.Equal(20, hero.PreviewDamage(40).ConcentrationDc);
        Assert.Equal(10, hero.PreviewDamage(40, DamageType.Fire).ConcentrationDc);   // сопротивление: 20 урона
        Assert.Equal(20, hero.PreviewDamage(20, DamageType.Cold).ConcentrationDc);   // уязвимость: 40 урона
    }

    [Fact]
    public void Concentration_NoCheckWithoutDamage()
    {
        var hero = Concentrating();
        Assert.Null(hero.PreviewDamage(10, DamageType.Poison).ConcentrationDc);
        Assert.Null(hero.PreviewDamage(1, DamageType.Fire).ConcentrationDc);
    }

    [Fact]
    public void Concentration_CheckEvenWhenTempAbsorbsEverything()
    {
        var outcome = Concentrating().PreviewDamage(3);

        Assert.Equal(3, outcome.AbsorbedByTemp);
        Assert.Equal(10, outcome.ConcentrationDc);
    }

    [Fact]
    public void Concentration_NoCheckWhenNotConcentrating()
    {
        Assert.Null(Hero().PreviewDamage(30).ConcentrationDc);
    }

    [Fact]
    public void Concentration_EndsAtZeroWithoutCheck()
    {
        var hero = Concentrating();

        var outcome = hero.TakeDamage(52);

        Assert.True(outcome.EndsConcentration);
        Assert.Null(outcome.ConcentrationDc);
        Assert.False(hero.Concentration.IsActive);
        Assert.Empty(hero.ActiveEffects);
    }

    [Fact]
    public void Concentration_EndsOnInstantDeath()
    {
        var hero = Concentrating();

        var outcome = hero.TakeDamage(99, DamageType.Cold);

        Assert.True(outcome.IsFatal);
        Assert.False(hero.Concentration.IsActive);
        Assert.Empty(hero.ActiveEffects);
    }
}

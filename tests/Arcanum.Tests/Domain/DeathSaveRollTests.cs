using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class DeathSaveRollTests
{
    private static Character Down() => new()
    {
        Name = "Герой",
        HitPoints = new() { Current = 0, Max = 58 },
    };

    [Theory]
    [InlineData(DeathSaveResult.Success, DeathSaveResult.Success)]
    [InlineData(DeathSaveResult.Failure, DeathSaveResult.Failure)]
    [InlineData(DeathSaveResult.Success, DeathSaveResult.Failure)]
    [InlineData(DeathSaveResult.Failure, DeathSaveResult.RolledOne)]
    public void Roll_OnlyOncePerTurn(DeathSaveResult first, DeathSaveResult second)
    {
        var hero = Down();

        Assert.Null(hero.RollDeathSave(first));
        int successes = hero.DeathSaves.Successes, failures = hero.DeathSaves.Failures;

        Assert.Contains("один раз за ход", hero.RollDeathSave(second));
        Assert.Equal(successes, hero.DeathSaves.Successes);
        Assert.Equal(failures, hero.DeathSaves.Failures);
    }

    [Fact]
    public void Roll_AllowedAgainOnNewTurn()
    {
        var hero = Down();
        hero.RollDeathSave(DeathSaveResult.Success);

        hero.NewTurn();

        Assert.Null(hero.RollDeathSave(DeathSaveResult.Failure));
        Assert.Equal(1, hero.DeathSaves.Successes);
        Assert.Equal(1, hero.DeathSaves.Failures);
    }

    [Fact]
    public void RolledOne_AddsTwoFailures()
    {
        var hero = Down();

        Assert.Null(hero.RollDeathSave(DeathSaveResult.RolledOne));

        Assert.Equal(2, hero.DeathSaves.Failures);
        Assert.False(hero.IsDead);
    }

    [Fact]
    public void RolledOne_CanKill()
    {
        var hero = Down();
        hero.DeathSaves.Set(0, 2);

        hero.RollDeathSave(DeathSaveResult.RolledOne);

        Assert.True(hero.IsDead);
    }

    [Fact]
    public void RolledTwenty_RestoresConsciousness()
    {
        var hero = Down();
        hero.DeathSaves.Set(1, 2);

        Assert.Null(hero.RollDeathSave(DeathSaveResult.RolledTwenty));

        Assert.Equal(1, hero.HitPoints.Current);
        Assert.Equal(0, hero.DeathSaves.Successes);
        Assert.Equal(0, hero.DeathSaves.Failures);
    }

    [Fact]
    public void ThirdSuccess_MakesStableAndNoMoreRollsAreNeeded()
    {
        var hero = Down();
        hero.DeathSaves.Set(2, 1);

        hero.RollDeathSave(DeathSaveResult.Success);
        hero.NewTurn();

        Assert.True(hero.DeathSaves.IsStable);
        Assert.NotNull(hero.RollDeathSave(DeathSaveResult.Failure));
    }

    [Fact]
    public void Roll_NotAvailableAboveZeroOrWhenDead()
    {
        var alive = new Character { HitPoints = new() { Current = 5, Max = 10 } };
        Assert.NotNull(alive.RollDeathSave(DeathSaveResult.Success));
        Assert.Equal(0, alive.DeathSaves.Successes);

        var dead = Down();
        dead.DeathSaves.MarkDead();
        Assert.NotNull(dead.RollDeathSave(DeathSaveResult.Success));
    }

    // Лимит касается только броска: урон при 0 хитов даёт провал независимо от него.
    [Fact]
    public void DamageStillAddsFailuresAfterTheRoll()
    {
        var hero = Down();
        hero.RollDeathSave(DeathSaveResult.Failure);

        hero.TakeDamage(1);
        hero.TakeDamage(1, isCritical: true);

        Assert.Equal(3, hero.DeathSaves.Failures);
        Assert.True(hero.IsDead);
    }

    [Fact]
    public void Undo_FixesMistakeAndReturnsTheRoll()
    {
        var hero = Down();
        hero.RollDeathSave(DeathSaveResult.Failure);

        hero.UndoDeathSave(isSuccess: false);

        Assert.Equal(0, hero.DeathSaves.Failures);
        Assert.Null(hero.DeathSaveError());
        Assert.Null(hero.RollDeathSave(DeathSaveResult.Success));
    }

    [Fact]
    public void Undo_CanBringBackFromThreeFailures()
    {
        var hero = Down();
        hero.DeathSaves.Set(0, 3);
        Assert.True(hero.IsDead);

        hero.UndoDeathSave(isSuccess: false);

        Assert.False(hero.IsDead);
    }
}

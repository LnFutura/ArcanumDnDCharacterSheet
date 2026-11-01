using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class HitPointsTests
{
    private static HitPoints Make(int current = 44, int max = 44, int temp = 0) =>
        new() { Current = current, Max = max, Temp = temp };

    [Fact]
    public void TakeDamage_ReducesCurrent()
    {
        var hp = Make();
        hp.TakeDamage(10);
        Assert.Equal(34, hp.Current);
    }

    [Fact]
    public void TakeDamage_TempAbsorbsFirst()
    {
        var hp = Make(temp: 5);
        hp.TakeDamage(10);
        Assert.Equal(0, hp.Temp);
        Assert.Equal(39, hp.Current); // 44 − (10 − 5)
    }

    [Fact]
    public void TakeDamage_EnoughTemp_CurrentUntouched()
    {
        var hp = Make(temp: 5);
        hp.TakeDamage(3);
        Assert.Equal(2, hp.Temp);
        Assert.Equal(44, hp.Current);
    }

    [Fact]
    public void TakeDamage_NeverBelowZero()
    {
        var hp = Make();
        hp.TakeDamage(100);
        Assert.Equal(0, hp.Current);
    }

    [Fact]
    public void TakeDamage_NegativeChangesNothing()
    {
        var hp = Make();
        hp.TakeDamage(-5);
        Assert.Equal(44, hp.Current);
    }

    [Theory]
    [InlineData(20, 10, 30)]
    [InlineData(40, 100, 44)]
    public void Heal_NeverAboveMax(int current, int heal, int expected)
    {
        var hp = Make(current: current);
        hp.Heal(heal);
        Assert.Equal(expected, hp.Current);
    }

    [Fact]
    public void Heal_NegativeChangesNothing()
    {
        var hp = Make(current: 20);
        hp.Heal(-5);
        Assert.Equal(20, hp.Current);
    }

    [Fact]
    public void SetTemp_KeepsLargerInsteadOfAdding()
    {
        var hp = Make();
        hp.SetTemp(8);
        hp.SetTemp(5);
        Assert.Equal(8, hp.Temp);

        hp.SetTemp(12);
        Assert.Equal(12, hp.Temp);
    }

    [Fact]
    public void TempAfter_OnlyPredicts()
    {
        var hp = Make();
        hp.SetTemp(8);

        Assert.Equal(8, hp.TempAfter(5));
        Assert.Equal(12, hp.TempAfter(12));
        Assert.Equal(8, hp.Temp);
    }

    [Fact]
    public void SetTemp_NegativeBecomesZero()
    {
        var hp = Make();
        hp.SetTemp(-3);
        Assert.Equal(0, hp.Temp);
    }
}

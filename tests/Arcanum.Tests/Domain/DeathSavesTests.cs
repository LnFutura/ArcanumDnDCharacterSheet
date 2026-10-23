using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class DeathSavesTests
{
    [Fact]
    public void Add_ClampsAtThree()
    {
        var saves = new DeathSaves();
        for (int i = 0; i < 5; i++) saves.AddSuccess();
        saves.AddFailure();

        Assert.Equal(3, saves.Successes);
        Assert.Equal(1, saves.Failures);
    }

    [Fact]
    public void Reset_ClearsBoth()
    {
        var saves = new DeathSaves { Successes = 2, Failures = 2 };
        saves.Reset();
        Assert.Equal(0, saves.Successes);
        Assert.Equal(0, saves.Failures);
    }

    [Theory]
    [InlineData(2, 1, 2, 1)]
    [InlineData(5, -1, 3, 0)]
    public void Set_ClampsToZeroToThree(int successes, int failures, int expectedSuccesses, int expectedFailures)
    {
        var saves = new DeathSaves();
        saves.Set(successes, failures);
        Assert.Equal(expectedSuccesses, saves.Successes);
        Assert.Equal(expectedFailures, saves.Failures);
    }
}

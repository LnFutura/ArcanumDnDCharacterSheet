using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class ResourceTests
{
    private static Resource LayOnHands() =>
        new() { Name = "Возложение рук", Current = 25, Max = 25, Recharge = RechargeType.LongRest };

    private static Resource ChannelDivinity() =>
        new() { Name = "Божественный канал", Current = 1, Max = 1, Recharge = RechargeType.ShortRest };

    [Fact]
    public void Use_SpendsGivenAmountFromPool()
    {
        var resource = LayOnHands();
        resource.Use(10);
        Assert.Equal(15, resource.Current);
    }

    [Fact]
    public void Use_DefaultsToOneAndNeverBelowZero()
    {
        var resource = ChannelDivinity();
        resource.Use();
        Assert.Equal(0, resource.Current);

        resource.Use(5);
        Assert.Equal(0, resource.Current);
    }

    [Fact]
    public void Restore_NeverAboveMax()
    {
        var resource = LayOnHands();
        resource.Use(10);
        resource.Restore(100);
        Assert.Equal(25, resource.Current);
    }

    [Fact]
    public void RestoreAll_FillsToMax()
    {
        var resource = LayOnHands();
        resource.Use(25);
        resource.RestoreAll();
        Assert.Equal(25, resource.Current);
    }

    [Fact]
    public void NewResources_GetDistinctIds()
    {
        Assert.NotEqual(LayOnHands().Id, LayOnHands().Id);
    }
}

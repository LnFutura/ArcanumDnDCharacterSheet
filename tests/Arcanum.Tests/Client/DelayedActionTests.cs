using Arcanum.Client.Components;

namespace Arcanum.Tests.Client;

public class DelayedActionTests
{
    [Fact]
    public async Task Action_RunsOnceAfterTypingStops()
    {
        int runs = 0;
        var done = new TaskCompletionSource();
        using var saving = new DelayedAction(TimeSpan.FromMilliseconds(40), () => { runs++; done.TrySetResult(); });

        saving.Schedule();
        saving.Schedule();
        saving.Schedule();
        Assert.True(saving.IsPending);

        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(120);

        Assert.Equal(1, runs);
        Assert.False(saving.IsPending);
    }

    [Fact]
    public async Task Cancel_DropsWaitingAction()
    {
        int runs = 0;
        using var saving = new DelayedAction(TimeSpan.FromMilliseconds(30), () => runs++);

        saving.Schedule();
        saving.Cancel();
        Assert.False(saving.IsPending);

        await Task.Delay(150);
        Assert.Equal(0, runs);
    }
}

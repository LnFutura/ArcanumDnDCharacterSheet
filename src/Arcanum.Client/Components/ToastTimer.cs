namespace Arcanum.Client.Components;

/// <summary>Короткое сообщение экрана, которое само исчезает через несколько секунд.</summary>
public sealed class ToastTimer(Action changed, TimeSpan duration) : IDisposable
{
    private CancellationTokenSource? _timer;

    public string? Text { get; private set; }

    public void Show(string text)
    {
        _timer?.Cancel();
        _timer = new CancellationTokenSource();
        Text = text;
        changed();
        _ = HideLaterAsync(_timer.Token);
    }

    public void Close()
    {
        _timer?.Cancel();
        if (Text is null) return;

        Text = null;
        changed();
    }

    public void Dispose() => _timer?.Cancel();

    private async Task HideLaterAsync(CancellationToken cancellation)
    {
        try
        {
            await Task.Delay(duration, cancellation);
            Text = null;
            changed();
        }
        catch (TaskCanceledException)
        {
            // Сообщение заменили новым или закрыли: его таймер больше не нужен.
        }
    }
}

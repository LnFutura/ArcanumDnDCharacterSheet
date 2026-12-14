namespace Arcanum.Client.Components;

/// <summary>
/// Действие, которое выполняется после паузы в наборе текста: каждая новая буква отодвигает его,
/// поэтому текст сохраняется один раз, когда игрок остановился, а не на каждую букву.
/// </summary>
public sealed class DelayedAction(TimeSpan pause, Action action) : IDisposable
{
    private CancellationTokenSource? _timer;

    /// <summary>Есть ли правка, которая ещё ждёт своей паузы.</summary>
    public bool IsPending => _timer is not null;

    public void Schedule()
    {
        _timer?.Cancel();
        var timer = _timer = new CancellationTokenSource();
        _ = RunLaterAsync(timer);
    }

    /// <summary>Не ждать паузы: отменить ожидание. Действие вызывающий выполняет сам.</summary>
    public void Cancel()
    {
        _timer?.Cancel();
        _timer = null;
    }

    public void Dispose() => Cancel();

    private async Task RunLaterAsync(CancellationTokenSource timer)
    {
        try
        {
            await Task.Delay(pause, timer.Token);
        }
        catch (TaskCanceledException)
        {
            // Пришла новая буква или ожидание отменили: этот таймер больше не нужен.
            return;
        }

        if (_timer != timer) return;

        _timer = null;
        action();
    }
}

namespace Gridly.Services;

public abstract class PeriodicRefreshBackgroundService : BackgroundService
{
    protected abstract TimeSpan Interval { get; }
    protected readonly TimeSpan DelayBetweenProviderCalls = TimeSpan.FromMinutes(1);
    protected Func<TimeSpan, CancellationToken, Task> Delay { get; set; } = Task.Delay;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            await RunRefresh(stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // A failed run must not stop the host; it is reported and retried on the next tick.
    protected async Task RunRefresh(CancellationToken stoppingToken)
    {
        try
        {
            await RefreshData(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            OnRefreshFailed(ex);
        }
    }

    protected abstract Task RefreshData(CancellationToken stoppingToken);

    protected virtual void OnRefreshFailed(Exception exception) { }
}

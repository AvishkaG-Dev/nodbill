using Nodbill.Application.Common;

namespace Nodbill.Api.BackgroundJobs;

/// <summary>Sends waiting emails while the API runs. A server that sleeps sends nothing until it wakes up.</summary>
internal sealed class OutboxWorker(OutboxProcessor outbox, ILogger<OutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                // One problem, such as a database restart, must not stop all later emails.
                try { while (await outbox.RunAsync(stoppingToken) > 0) { } }
                catch (Exception e) when (e is not OperationCanceledException) { logger.LogError(e, "Waiting emails could not be handled. Trying again soon."); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { } // The server is stopping.
    }
}

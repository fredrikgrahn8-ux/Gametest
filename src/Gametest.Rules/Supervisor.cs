namespace Gametest.Rules;

/// <summary>
/// Runs the parts of a server side by side. When one part ends or fails, the others are cancelled and awaited, so a
/// server never goes on half alive.
/// </summary>
public static class Supervisor
{
    /// <summary>
    /// Runs every part until the token is cancelled or one part ends. Returns false when a part failed or ended
    /// without the token being cancelled, after logging why as "<c>name</c> stops because ...".
    /// </summary>
    public static async Task<bool> RunAsync(string name, TextWriter log, CancellationToken cancellation, params Func<CancellationToken, Task>[] parts)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(parts);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var tasks = parts.Select(part => Task.Run(() => part(linked.Token), CancellationToken.None)).ToList();

        await Task.WhenAny(tasks).ConfigureAwait(false);
        await linked.CancelAsync().ConfigureAwait(false);

        var healthy = true;
        foreach (var task in tasks)
        {
            try
            {
                await task.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested || linked.IsCancellationRequested)
            {
                // Ended with the token.
            }
            catch (Exception e)
            {
                healthy = false;
                await log.WriteLineAsync($"{name} stops because a part of it failed: {e.Message}").ConfigureAwait(false);
            }
        }

        if (healthy && !cancellation.IsCancellationRequested)
        {
            await log.WriteLineAsync($"{name} stops because a part of it ended unexpectedly").ConfigureAwait(false);
            healthy = false;
        }

        return healthy;
    }
}

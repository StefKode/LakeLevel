using Microsoft.EntityFrameworkCore;

namespace LakeLevel.App.Adapters.Storage;

/// <summary>
/// Only relevant on DB schema changes which are perfomed under manaual control
/// Therefore excluded from coverage
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DbInitialize(
    IDbContextFactory<RepoDbContext> contextFactory,
    ILogger<DbInitialize> logger)
    : IHostedLifecycleService
{
    /// <summary>
    /// This method is ensured to be executed before any hosting service starts
    /// we use it to do any EF migrations
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        // get our RepoDBContext
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (context.Database.IsRelational())
        {
            logger.LogInformation("Applying database migrations");
            await context.Database.MigrateAsync(cancellationToken);
        }
    }

    public Task StartAsync(CancellationToken ct) => Task.CompletedTask;
    public Task StartedAsync(CancellationToken ct) => Task.CompletedTask;
    public Task StoppingAsync(CancellationToken ct) => Task.CompletedTask;
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
    public Task StoppedAsync(CancellationToken ct) => Task.CompletedTask;
}
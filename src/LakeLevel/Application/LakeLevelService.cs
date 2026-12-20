using LakeLevel.Application.Storage;
using LakeLevel.Application.Acquisition;

/// <summary>
/// Runs the scheduled acquisition, conversion, publication, and storage of water-level readings.
/// </summary>
namespace LakeLevel.Application;

/// <summary>Periodically reads and publishes water-level measurements.</summary>
class LakeLevelService(ILogger<LakeLevelService> logger,
                        IMeasurementReader reader,
                        IScheduler scheduler,
                        LakeLevelModel LLmodel,
                        IMeasurementStorage storage) : BackgroundService
{
    private readonly IScheduler Schedule = scheduler;
    private readonly LakeLevelModel model = LLmodel;

    // Implementation
    /// <summary>Runs the monitoring loop until cancellation is requested.</summary>
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Start Monitoring");
        logger.LogInformation(Schedule.ToString());

        while (!cancellationToken.IsCancellationRequested)
        {
            if (Schedule.CheckTrigger())
            {
                var (status, level) = await reader.GetMeasurementAsync();

                // the checking on level is technically redundant, but the convention of
                // a positive status and a non-null value cannot be expressed so we add this check here
                if (status == MeaurementReaderResult.READING_OK && level is { } validLevel)
                {
                    model.Update(Level: validLevel, Time: DateTimeOffset.UtcNow);
                    // only store if not null 
                    if (model.Measurement is { } measurement)
                    {
                        await storage.StoreMeasurementAsync(measurement, cancellationToken);
                        logger.LogInformation("The waterlevel is {Level}", level.ToString());
                    } else
                    {
                        logger.LogWarning("Water level could not be read from port");
                    }
                }
            }
            await Schedule.WaitAsync(cancellationToken);
        }
    }
}
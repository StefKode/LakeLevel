using LakeLevel.Application.Storage;
using LakeLevel.Application.Acquisition;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Runs the scheduled acquisition, conversion, publication, and storage of water-level readings.
/// </summary>
namespace LakeLevel.Application;

/// <summary>Periodically reads and publishes water-level measurements.</summary>
public class LakeLevelService(ILogger<LakeLevelService> logger,
                       IMeasurementReader reader,
                       IScheduler scheduler,
                       ILakeLevelModel LLmodel,
                       WaterLevelConversion converter,
                       IMeasurementStorage storage) : BackgroundService
{
    private readonly IScheduler Schedule = scheduler;
    private readonly ILakeLevelModel model = LLmodel;
    private readonly WaterLevelConversion Converter = converter;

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
                var absLevel = await reader.GetMeasurementAsync(cancellationToken);

                // the checking on level is technically redundant, but the convention of
                // a positive status and a non-null value cannot be expressed so we add this check here
                if (absLevel is { } validAbsLevel)
                {
                    model.Update(Level: Converter.GetRelativeLevel(validAbsLevel), 
                                 Time: DateTimeOffset.UtcNow);

                    // only store if not null 
                    if (model.Measurement is { } measurement)
                    {
                        await storage.StoreMeasurementAsync(measurement, 
                                                            Converter.BaseLevel_NN,
                                                            cancellationToken);

                        logger.LogInformation("The waterlevel is {Level}", absLevel.ToString());
                    } else
                    {
                        logger.LogWarning("Water level could not be read from port");
                    }
                } else
                {
                    logger.LogWarning("No measurement read");
                }
            }
            await Schedule.WaitAsync(cancellationToken);
        }
    }
}

public class WaterLevelConversion(WaterLevelSourceConfig config)
{
    public float BaseLevel_NN {get;} = config.BaseLevelNN;

    public float GetRelativeLevel(float absLevel)
    {
        return MathF.Round(absLevel - BaseLevel_NN, 1);
    }
}
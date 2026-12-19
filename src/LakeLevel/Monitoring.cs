using LakeLevel.Aquisition;
using LakeLevel.Model;
using LakeLevel.Storage;

/// <summary>
/// Runs the scheduled acquisition, conversion, publication, and storage of water-level readings.
/// </summary>
namespace LakeLevel;

/// <summary>Periodically reads and publishes water-level measurements.</summary>
class MonitoringService(ILogger<MonitoringService> logger,
                        WaterLevel waterLevel,
                        WaterParser waterParser,
                        WebReader webReader,
                        IScheduler scheduler,
                        LakeLevelModel LLmodel,
                        MeasurementStorage storage) : BackgroundService
{
    private readonly WaterLevel waterlevel = waterLevel;
    private readonly WaterParser waterParser = waterParser;
    private readonly WebReader webReader = webReader;
    private readonly IScheduler Schedule = scheduler;
    private readonly LakeLevelModel model = LLmodel;
    private readonly MeasurementStorage store = storage;

    // Implementation
    /// <summary>Runs the monitoring loop until cancellation is requested.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Start Monitoring");
        logger.LogInformation(Schedule.ToString());

        while (!stoppingToken.IsCancellationRequested)
        {
            if (Schedule.CheckTrigger())
            {
                string page = await webReader.Get();
                float level = default;

                if (waterParser.Parse(page, out float level_nn))
                {
                    level = waterlevel.GetLevel(level_nn);
                    model.Update(Level: level, Time: DateTimeOffset.UtcNow);

                    // work on a copy for consistency
                    var measurement = model.Measurement;
                    if (measurement is not null)
                    {
                        await store.StoreMeasurementAsync(measurement,
                                                          waterlevel.BaseLevel,
                                                          stoppingToken);
                    } 
                }
                logger.LogInformation("The waterlevel is {Level}", level.ToString());
            }
            await Schedule.WaitAsync(stoppingToken);
        }
    }
}
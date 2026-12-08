using System.Globalization;

using LakeLevel.Aquisition;
using LakeLevel.API;
namespace LakeLevel;

/// <summary>Periodically reads and publishes water-level measurements.</summary>
class MonitoringService(ILogger<MonitoringService> logger,
                        WaterLevel waterLevel,
                        WaterParser waterParser,
                        WebReader webReader,
                        Scheduler scheduler,
                        ILakeLevelService lakeLevelService) : BackgroundService
{
    private readonly WaterLevel waterlevel = waterLevel;
    private readonly WaterParser waterParser = waterParser;
    private readonly WebReader webReader = webReader;
    private readonly Scheduler Schedule = scheduler;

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
                    lakeLevelService.Update(Level: level,
                                            Time: DateTimeOffset.Now);
                }
                logger.LogInformation("The waterlevel is {Level}", level.ToString());
            }
            await Schedule.WaitAsync();
        }
    }
}
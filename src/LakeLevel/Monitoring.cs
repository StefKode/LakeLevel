using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using LakeLevel.Aquisition;
using LakeLevel.Support;
namespace LakeLevel;

class MonitoringService(ILogger<MonitoringService> logger,
                        WaterLevel waterLevel,
                        WaterParser waterParser,
                        WebReader webReader,
                        IOptions<SchedulerSettings> sched_opt) : BackgroundService
{
    private readonly WaterLevel waterlevel = waterLevel;
    private readonly WaterParser waterParser = waterParser;
    private readonly WebReader webReader = webReader;
    private readonly Scheduler Schedule = new(sched_opt);

    // Implementation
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
                }
                logger.LogInformation("The waterlevel is " + level.ToString());
            }
            await Schedule.WaitAsync();
        }
    }
}
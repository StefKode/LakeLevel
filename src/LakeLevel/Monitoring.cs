using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using LakeLevel.Aquisition;
using LakeLevel.Support;
namespace LakeLevel;

class MonitoringService(ILogger<MonitoringService> logger,
                        WaterLevel waterLevel,
                        WaterParser waterParser,
                        WebReader webReader) : BackgroundService
{
    private readonly WaterLevel waterlevel = waterLevel;
    private readonly WaterParser waterParser = waterParser;
    private readonly WebReader webReader = webReader;
    private readonly Scheduler Schedule = new(TimeOnly.ParseExact("17:33:00", "HH:mm:ss"), 10);

    // Implementation
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (! Schedule.CheckTrigger())
            {
                await Schedule.WaitAsync();
                continue;
            } 
            string page = await webReader.Get();
            float level = default;
            
            if (waterParser.Parse(page, out float level_nn)) {
                level = waterlevel.GetLevel(level_nn);
            }
            logger.LogInformation("The waterlevel is " + level.ToString());
        }
    }
}
using Microsoft.Extensions.Hosting;
using LakeLevel.Aquisition;
namespace LakeLevel;

class MonitoringService(WaterLevel waterLevel,
                        WaterParser waterParser,
                        WebReader webReader) : BackgroundService
{
    private readonly WaterLevel waterlevel = waterLevel;
    private readonly WaterParser waterParser = waterParser;
    private readonly WebReader webReader = webReader;

    // Implementation
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            string page = await webReader.Get();
            float level = default;
            
            if (waterParser.Parse(page, out float level_nn)) {
                level = waterlevel.GetLevel(level_nn);
            }
            Console.WriteLine(level);
            break;
        }
    }
}
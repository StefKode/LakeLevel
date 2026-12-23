using LakeLevel.Application.Acquisition;

/// <summary>
/// Orchestrates reading of the water level from the web page
/// </summary>
namespace LakeLevel.Adapters.Acquisition;

/// <summary>Converts measured elevation to a level relative to the configured base.</summary>
class WaterLevelAdapter(ILogger<WaterLevelAdapter> logger, 
                        WaterParser parser,
                        WebReader webRead)
                        : IMeasurementReader
{
    private readonly WaterParser Parser = parser;
    private readonly WebReader WebRead = webRead;

    public async Task<float?> GetMeasurementAsync(CancellationToken cancellationToken)
    {
        string page = await WebRead.Get(cancellationToken);

        if (Parser.Parse(page, out float level_nn))
        {

            return level_nn;
        }
        logger.LogWarning("Parsing of value failed");
        return null;
    }
}


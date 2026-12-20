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

    public async Task<(MeaurementReaderResult, float?)> GetMeasurementAsync()
    {
        string page = await WebRead.Get();

        if (Parser.Parse(page, out float level_nn))
        {
            return (MeaurementReaderResult.READING_OK, level_nn);
        }
        logger.LogWarning("Parsing of value failed");
        return (MeaurementReaderResult.READING_ERROR, null);
    }
}


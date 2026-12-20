using Microsoft.Extensions.Options;

using LakeLevel.Adapters.Settings;
using LakeLevel.Adapters.Acquisition;
using LakeLevel.Application.Acquisition;

/// <summary>
/// Orchestrates reading of the water level from the web page
/// </summary>
namespace LakeLevel.Adapters.Acquisition;

/// <summary>Converts measured elevation to a level relative to the configured base.</summary>
class WaterLevelAdapter(ILogger<WaterLevelAdapter> logger, 
                        IOptions<WaterLevelSource> options,
                        WaterParser parser,
                        WebReader webRead)
                        : IMeasurementReader
{
    public readonly float BaseLevel = options.Value.BaseLevel_NN;
    private readonly WaterParser Parser = parser;
    private readonly WebReader WebRead = webRead;

    /// <summary>Returns the relative level rounded to one decimal place.</summary>
    private float GetLevel(float level_over_nn)
    {
        logger.LogInformation("Level=" + level_over_nn.ToString() + " BaseLevel_NN=" + BaseLevel.ToString());
        // Convert the measured elevation to a level relative to the configured base.
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }

    public async Task<(MeaurementReaderResult, float?)> GetMeasurementAsync()
    {
        string page = await WebRead.Get();

        if (Parser.Parse(page, out float level_nn))
        {
            return (MeaurementReaderResult.READING_OK, GetLevel(level_nn));
        }
        logger.LogWarning("Parsing of value failed");
        return (MeaurementReaderResult.READING_ERROR, null);
    }
}
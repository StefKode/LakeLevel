using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

using LakeLevel.Support;

namespace LakeLevel.Aquisition;

/// <summary>Converts measured elevation to a level relative to the configured base.</summary>
class WaterLevel(ILogger<WaterLevel> logger, IOptions<WaterLevelSource> options)
{
    private readonly float BaseLevel = options.Value.BaseLevel_NN;

    /// <summary>Returns the relative level rounded to one decimal place.</summary>
    public float GetLevel(float level_over_nn)
    {
        logger.LogInformation("Level=" + level_over_nn.ToString() + " BaseLevel_NN=" + BaseLevel.ToString());
        // Convert the measured elevation to a level relative to the configured base.
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }
}
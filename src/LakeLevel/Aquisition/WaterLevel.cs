using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

using LakeLevel.Support;

namespace LakeLevel.Aquisition;

class WaterLevel(ILogger<WaterLevel> logger, IOptions<WaterLevelSource> options)
{
    private readonly float BaseLevel = options.Value.BaseLevel_NN;

    public float GetLevel(float level_over_nn)
    {
        logger.LogInformation("Level=" + level_over_nn.ToString() + " BaseLevel_NN=" + BaseLevel.ToString());
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }
}
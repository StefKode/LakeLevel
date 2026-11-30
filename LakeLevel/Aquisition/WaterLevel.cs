using Microsoft.Extensions.Options;
using LakeLevel.Support;

namespace LakeLevel.Aquisition;

public class WaterLevel(IOptions<WaterLevelSource> options)
{
    private readonly float BaseLevel = options.Value.BaseLevel_NN;

    public float GetLevel(float level_over_nn)
    {
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }
}
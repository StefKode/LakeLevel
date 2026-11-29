
namespace LakeLevel.Aquisition;

class WaterLevel
{
    private const float BaseLevel = 378.0f;

    public static float GetLevel(float level_over_nn)
    {
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }
}
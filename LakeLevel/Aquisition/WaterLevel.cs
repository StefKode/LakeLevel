
namespace LakeLevel.Aquisition;

public class WaterLevel
{
    private const float BaseLevel = 378.0f;

    public float GetLevel(float level_over_nn)
    {
        return MathF.Round(level_over_nn - BaseLevel, 1);
    }
}
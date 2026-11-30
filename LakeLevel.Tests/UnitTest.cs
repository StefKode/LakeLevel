using LakeLevel.Aquisition;

namespace LakeLevel.Tests;

public class UnitTests
{
    [Fact]
    public void GetLevel_SubtractsBaseAndRoundsToOneDecimal()
    {
        var waterLevel = new WaterLevel();
        float check_value = waterLevel.GetLevel(403.64f);
        float difference  = check_value - 25.6f;
        Assert.True(MathF.Abs(difference) < 0.01f);
    }

}

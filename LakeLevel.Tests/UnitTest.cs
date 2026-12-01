using Microsoft.Extensions.Options;
using LakeLevel.Aquisition;
using LakeLevel.Support;

namespace LakeLevel.Tests;

public class UnitTests
{
    [Fact]
    public void WaterLevelSource_GetLevel()
    {
        var options = Options.Create(new WaterLevelSource
        {
            Url = "https://example.org",
            BaseLevel_NN = 378.0f
        });
        var waterLevel = new WaterLevel(options);
        float check_value = waterLevel.GetLevel(403.64f);
        float difference  = check_value - 25.6f;
        Assert.True(MathF.Abs(difference) < 0.01f);
    }

   [Fact]
   public void WaterParser_Parse()
   { 
        var waterLevelParser = new WaterParser();
   } 
}

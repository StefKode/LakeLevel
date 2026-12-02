using Microsoft.Extensions.Options;
using LakeLevel.Aquisition;
using LakeLevel.Support;
using System.Net.Http;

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

   [Theory]
   [InlineData("EMPTY STRING",   false, "")]
   [InlineData("NON-DECIMAL",    false, "1")]
   [InlineData("NON-DECIMAL",    false, "1.0")]
   [InlineData("1-DIGIT",        true,"Uhr: <b> 4,1 </b> m NN")]
   [InlineData("3-DIGIT",        true,"Uhr: <b> 400,1 </b> m NN")]
   [InlineData("DOUBLE-DECIMAL", true,"Uhr: <b> 400,01 </b> m NN")]
   [InlineData("NO-NUMBER",      false, "wrong data")]
   public void WaterParser_Parse_CanCannot(string description, bool result, string test_str)
   { 
        Console.WriteLine(description);
        var waterLevelParser = new WaterParser();
        Assert.True(result == waterLevelParser.Parse(test_str, out float ignore_val));
   } 

   [Theory]
   [InlineData("OK SIZE",     20000, true)]
   [InlineData("TOO BIG",     20001, false)]
   [InlineData("WAY TOO BIG", 40000, false)]
    public void WaterParser_Parse_TooBig(string description, int testSize, bool expectOK)
   { 
        Console.WriteLine(description);
        var waterLevelParser = new WaterParser();
        string makeItParse = new("Uhr: <b> 4,1 </b> m NN");

        // add a reading to the string to make the parsing pass - here the only concern is length
        string Page = new string('A', testSize - makeItParse.Length) + makeItParse;
        Assert.True(expectOK == waterLevelParser.Parse(Page, out float ignore_val));
   } 

   [Fact]
   public async Task Web_WebReader_simple()
   { 
        var options = Options.Create(new WaterLevelSource { Url = "dumy-url", BaseLevel_NN = 0.0f});

        var httpMock = new HttpMock { TestData = "This is test data" };
        var webReader = new WebReader(options, httpMock);

        Assert.Equal(httpMock.TestData, await webReader.Get());
   }
}

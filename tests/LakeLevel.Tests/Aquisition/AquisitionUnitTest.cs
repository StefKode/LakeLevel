using Microsoft.Extensions.Options;

using LakeLevel.Acquisition;
using LakeLevel.Support;

using LakeLevel.Tests.Mocks;

/// <summary>
/// Tests water-level conversion, source-page parsing, and HTTP reading components.
/// </summary>
namespace LakeLevel.Tests.Acquisition;

/// <summary>Tests water-level acquisition.</summary>
[Trait("Env", "Actions")]
public class AcquisitionUnitTests
{
     /// <summary>Checks conversion relative to the configured base level.</summary>
     [Fact(DisplayName = "WaterLevel Source")]
     public void WaterLevelSource_GetLevel()
     {
          var options = Options.Create(new WaterLevelSource
          {
               Url = "https://example.org",
               BaseLevel_NN = 378.0f
          });
          LoggerMock<WaterLevel> logger = new();
          var waterLevel = new WaterLevel(logger, options);
          float check_value = waterLevel.GetLevel(403.64f);
          float difference = check_value - 25.6f;
          Assert.True(MathF.Abs(difference) < 0.01f);
     }

     /// <summary>Checks which page snippets contain a parseable reading.</summary>
     [Theory(DisplayName = "WaterLevel Parser - Can/Cannot")]
     [InlineData(false, "")]
     [InlineData(false, "1")]
     [InlineData(false, "1.0")]
     [InlineData(true, "Uhr: <b> 4,1 </b> m NN")]
     [InlineData(true, "Uhr: <b> 400,1 </b> m NN")]
     [InlineData(true, "Uhr: <b> 400,01 </b> m NN")]
     [InlineData(false, "wrong data")]
     public void WaterParser_Parse_CanCannot(bool result, string test_str)
     {
          var waterLevelParser = new WaterParser();
          Assert.Equal(result, waterLevelParser.Parse(test_str, out float ignore_val));
     }

     /// <summary>Checks the parser's page-length limit.</summary>
     [Theory(DisplayName = "WaterLevel Parser - TooBig")]
     [InlineData(20000, true)]
     [InlineData(20001, false)]
     [InlineData(40000, false)]
     public void WaterParser_Parse_TooBig(int testSize, bool expectOK)
     {
          var waterLevelParser = new WaterParser();
          string makeItParse = new("Uhr: <b> 4,1 </b> m NN");

          // add a reading to the string to make the parsing pass - here the only concern is length
          string Page = new string('A', testSize - makeItParse.Length) + makeItParse;
          Assert.Equal(expectOK, waterLevelParser.Parse(Page, out float ignore_val));
     }

     /// <summary>Checks that the reader returns the HTTP response content.</summary>
     [Fact(DisplayName ="WebReader simple")]
     public async Task Web_WebReader_simple()
     {
          var options = Options.Create(new WaterLevelSource { Url = "dumy-url", BaseLevel_NN = 0.0f });

          var httpMock = new HttpMock { MockedResponse = "This is test data" };
          var webReader = new WebReader(options, httpMock);

          Assert.Equal(httpMock.MockedResponse, await webReader.Get());
     }

     /// <summary>Checks that the HTTP adapter returns the response body.</summary>
     [Fact(DisplayName ="HttpClientAdapter simple")]
     public async Task Web_HttpClientAdapter_simple()
     {
          string testData = "This is test data";
          var handler = new HttpMessageHandlerMock(_ => new HttpResponseMessage{Content = new StringContent(testData)});
          var client = new HttpClient(handler);
          var httpClientAdapter = new HttpClientAdapter(client); 
          string url = "https://example.org";
          
          Assert.Equal(testData, await httpClientAdapter.GetStringAsync(url));
     }
}

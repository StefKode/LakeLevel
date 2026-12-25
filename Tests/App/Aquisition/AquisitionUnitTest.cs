using Microsoft.Extensions.Options;

using LakeLevel.App.Adapters.Acquisition;
using LakeLevel.App;

using LakeLevel.Tests.App.Mocks;

/// <summary>
/// Tests water-level conversion, source-page parsing, and HTTP reading components.
/// </summary>
namespace LakeLevel.Tests.Acquisition;

/// <summary>Tests water-level acquisition.</summary>
[Trait("Env", "Actions")]
public class AcquisitionUnitTests
{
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
          string url = "https://dummy-url/";
          string testContent = "test content";
          var options = Options.Create(new WaterLevelSource { Url = url, BaseLevel_NN = 0.0f });

          using var httpClient = new HttpClient(new StubHandler((request,_) =>
          {
               Assert.Equal(url, request.RequestUri!.ToString());
               return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
               {
                    // convert string to HTTP content
                    Content = new StringContent(testContent)
               });
          }));
          var webReader = new WebReader(options, httpClient);

          Assert.Equal(testContent, await webReader.Get(CancellationToken.None));
     }
}

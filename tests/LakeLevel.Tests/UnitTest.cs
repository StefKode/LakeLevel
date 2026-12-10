using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Net;
using Moq;

using LakeLevel.Aquisition;
using LakeLevel.Support;
using LakeLevel.Model;
using LakeLevel.Storage;
using Microsoft.EntityFrameworkCore.Internal;

namespace LakeLevel.Tests;

/// <summary>Tests water-level acquisition, scheduling, and monitoring.</summary>
public class UnitTests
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

     /// <summary>Checks trigger boundaries against a controlled clock.</summary>
     [Theory(DisplayName = "Scheduler Time Test")]

     // (5.12.) LAST_00:55-->TRIG_01:00-->CUR_01:05
     [InlineData(true,  "01:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:05:00Z")]
     
     // (5.12.) LAST_00:55-->TRIG_01:00|CUR_01:00
     [InlineData(true,  "01:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:00:00Z")]

     // (4.12.) LAST_23:55-->(5.12.)-->TRIG_00:05-->CUR_00:10
     [InlineData(true,  "00:05:00", "2026-12-04T23:55:00Z", "2026-12-05T00:10:00Z")]

     // (4.12.) LAST_23:55-->(5.12.)-->CUR_00:04-->TRIG00:05
     [InlineData(false, "00:05:00", "2026-12-04T23:55:00Z", "2026-12-05T00:04:00Z")]
     
     // (5.12.) LAST_01:00|TRIG_01:00-->CUR_01:10
     [InlineData(false, "01:00:00", "2026-12-05T01:00:00Z", "2026-12-05T01:10:00Z")]

     // (5.12.) LAST_00:55-->CUR_01:05-->TRIG_03:00
     [InlineData(false, "03:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:05:00Z")]
    public async Task Scheduler_timeCheck(bool trigger,
                                          string triggerTime,
                                          string lastTime,
                                          string currentTime)
     {
          // Virtual Time
          var vclock = new FakeTimeProvider();
          // init LAST TIME
          vclock.AdjustTime(DateTimeOffset.Parse(lastTime));

          // Settings and Scheduler
          var options = Options.Create(new SchedulerSettings
          {
               ReadingAt = triggerTime,
               SchedulerResolution_s = 5,
               AlwaysTrigger = false
          });
          // Construction captures the previous polling time from the fake clock.
          var scheduler = new Scheduler(options, vclock);

          // Test
          // advance to CURRENT TIME
          vclock.AdjustTime(DateTimeOffset.Parse(currentTime));
          Assert.Equal(trigger, scheduler.CheckTrigger());
     }

     /// <summary>Checks that the polling delay completes at the configured interval.</summary>
     [Fact(DisplayName = "Scheduler WaitAsync")]
     public async Task Scheduler_WaitAsync()
     {
          // Virtual Time
          var vclock = new FakeTimeProvider();
          // init LAST TIME
          vclock.AdjustTime(DateTimeOffset.Now);

          // Settings and Scheduler
          var options = Options.Create(new SchedulerSettings
          {
               ReadingAt = "00:00:00",
               SchedulerResolution_s = 10,
               AlwaysTrigger = false
          });
          var scheduler = new Scheduler(options, vclock);

          // put the wait function on a task
          // check that there is no immediate completion
          Task task = scheduler.WaitAsync();
          Assert.False(task.IsCompleted);

          // advance time closely before the trigger point
          // check no premature completion
          vclock.Advance(TimeSpan.FromSeconds(9));
          Assert.False(task.IsCompleted);

          // Advance the fake clock; the timeout below uses real time to catch a stuck wait.
          vclock.Advance(TimeSpan.FromSeconds(1));
          // make sure task is completed (timeout if not)
          await task.WaitAsync(TimeSpan.FromSeconds(2));

          // check task completed
          Assert.True(task.IsCompletedSuccessfully);
     }

    [Theory(DisplayName = "API Tests")] 
    [InlineData(false, HttpStatusCode.OK, "/api/lakelevel")] 
    [InlineData(true, HttpStatusCode.NotFound, "/api/lakelevel")] 
    [InlineData(false, HttpStatusCode.NotFound, "/api/")] 
     public async Task REST_API_tests(bool isNull, HttpStatusCode expStatus, string uri)
     {
          // Create test data
          var expected = new LakeLevelMeasurement(
                                   Level: 1.2f,
                                   Time: DateTimeOffset.Now);

          // Mock LakeLevel service
          var service = new Mock<ILakeLevelModel>();
          service.SetupGet(s => s.Measurement).Returns(isNull?null:expected);

          //Storage
          var dbOpts = new DbContextOptionsBuilder<RepoDbContext>()
                              .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
          var dbContext = new PooledDbContextFactory<RepoDbContext>(dbOpts);
          var store = new MeasurementStorage(dbContext);


          // Mock WebServer and API
          await using var app = new TestWebServer(service.Object, store);
          await app.StartAppAsync();
          using var client = app.GetTestClient();

          // Get request for measurement
          using var response = await client.GetAsync(uri);
          Assert.Equal(expStatus, response.StatusCode);

          if (response.StatusCode == HttpStatusCode.OK){ 
               var actual = await response.Content.ReadFromJsonAsync<LakeLevelMeasurement>();
               Assert.Equal(expected, actual);
          } 
     } 
 
     // INTEGRATION TESTS
    /// <summary>Checks that monitoring logs a converted reading from the source.</summary>
    [Fact]
    public async Task MonitoringService_straight()
    {
          // WaterLevel
          var options= Options.Create(new WaterLevelSource
          {
               Url = "https://example.org",
               BaseLevel_NN = 378.0f
          });
          float targetValue = 22.1f;
          float valueNN = options.Value.BaseLevel_NN + targetValue;
          string valueNN_str = valueNN.ToString("F1", CultureInfo.GetCultureInfo("de-DE"));

          LoggerMock<WaterLevel> waterLevelLogger = new();
          var waterLevel = new WaterLevel(waterLevelLogger, options);

          // WaterParser
          var waterLevelParser = new WaterParser();

          // WebReader
          Console.WriteLine($"Uhr: <b> {valueNN_str} </b> m NN");
          Console.WriteLine(targetValue);

          var httpMock = new HttpMock { MockedResponse = $"Uhr: <b> {valueNN_str} </b> m NN"};
          var webReader = new WebReader(options, httpMock);

          // Logger
          LoggerMock<MonitoringService> logger = new();
          var readingReceived = new TaskCompletionSource(
               TaskCreationOptions.RunContinuationsAsynchronously);
          int evalCount = 0;
          logger.OnLog = message =>
          {
               evalCount++;
               // Stop waiting for the reading after four logs so the assertion can report failure.
               if ((evalCount > 3) || message.Contains("22,1"))
               {
                    readingReceived.SetResult();
               }
          };

          // API
          var service = new LakeLevelModel();

          //Storage
          var dbOpts = new DbContextOptionsBuilder<RepoDbContext>()
                              .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
          var dbContext = new PooledDbContextFactory<RepoDbContext>(dbOpts);
          var store = new MeasurementStorage(dbContext);

          // Settings
          var sched_opt = Options.Create(new SchedulerSettings
          {
               ReadingAt = "12:00:00",
               SchedulerResolution_s = 1,
               AlwaysTrigger = true
          });
          var scheduler = new Scheduler(sched_opt, TimeProvider.System);
          // Component under test
          var monitoringService = new MonitoringService(logger, 
                                                       waterLevel, 
                                                       waterLevelParser, 
                                                       webReader, 
                                                       scheduler,
                                                       service,
                                                       store);

          await monitoringService.StartAsync(CancellationToken.None);
          await readingReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));
          await monitoringService.StopAsync(CancellationToken.None);

          // use float variable to match CultureInfo with logging entry
          Assert.Contains(logger.Entries, e => e.Message.Contains($"{targetValue:F1}"));

          // Add REST API Test with the existing setup

          // Mock WebServer and API
          await using var app = new TestWebServer(service, store);
          await app.StartAppAsync();
          using var client = app.GetTestClient();

          // Get request for measurement
          using var response = await client.GetAsync("/api/lakelevel");

          // Evaluate
          Assert.Equal(HttpStatusCode.OK, response.StatusCode);
          var actual = await response.Content.ReadFromJsonAsync<LakeLevelMeasurement>();
          Assert.NotEqual((LakeLevelMeasurement?)null, actual);
          Assert.Equal(targetValue, actual.Level);
    }  


}

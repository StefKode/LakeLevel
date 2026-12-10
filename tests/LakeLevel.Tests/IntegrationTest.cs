using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Net;

using LakeLevel.Aquisition;
using LakeLevel.Support;
using LakeLevel.Model;
using LakeLevel.Storage;

using LakeLevel.Tests.Mocks;
using LakeLevel.Tests.API;

namespace LakeLevel.Tests;

/// <summary>Integration Tests</summary>
public class IntegegrationTests
{
    /// <summary>Checks that monitoring logs a converted reading from the source.</summary>
    [Fact]
    public async Task Integration_Test()
    {
          // WaterLevel
          var options= Options.Create(new WaterLevelSource
          {
               Url = "https://example.org",
               BaseLevel_NN = 378.0f
          });
          float targetLevel = 22.1f;
          float valueNN = options.Value.BaseLevel_NN + targetLevel;
          string valueNN_str = valueNN.ToString("F1", CultureInfo.GetCultureInfo("de-DE"));

          LoggerMock<WaterLevel> waterLevelLogger = new();
          var waterLevel = new WaterLevel(waterLevelLogger, options);

          // WaterParser
          var waterLevelParser = new WaterParser();

          // WebReader
          //Console.WriteLine($"Uhr: <b> {valueNN_str} </b> m NN");
          //Console.WriteLine(targetLevel);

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
               // else it returns after receiving the correct message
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
          Assert.Contains(logger.Entries, e => e.Message.Contains($"{targetLevel:F1}"));

          // Add REST API Test with the existing setup

          // Mock WebServer and API
          await using var app = new TestWebServer(service, store);
          await app.StartAppAsync();
          using var client = app.GetTestClient();

          // Get request for measurement
          using var responseA = await client.GetAsync("/api/lakelevel");

          // Evaluate
          Assert.Equal(HttpStatusCode.OK, responseA.StatusCode);
          var actualA = await responseA.Content.ReadFromJsonAsync<LakeLevelMeasurement>();
          Assert.NotNull(actualA);
          Assert.Equal(targetLevel, actualA.Level);

          // Get request for measurement
          using var responseB = await client.GetAsync("/api/last-values");

          // Evaluate
          Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);
          var actualB = await responseB.Content.ReadFromJsonAsync<List<LakeLevelMeasurement>>();
          Assert.NotNull(actualB);
          Assert.True(actualB.Count >= 1);
          Assert.Equal(targetLevel, actualB[0].Level);
    }  


}

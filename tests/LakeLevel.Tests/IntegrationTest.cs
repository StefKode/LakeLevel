using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using Moq;

using LakeLevel.Aquisition;
using LakeLevel.Support;
using LakeLevel.Model;
using LakeLevel.Storage;

using LakeLevel.Tests.Mocks;
using LakeLevel.Tests.API;

/// <summary>
/// Exercises the monitoring pipeline, persisted readings, and API responses together.
/// </summary>
namespace LakeLevel.Tests;

/// <summary>Integration Tests</summary>
[Trait("Env", "Actions")]
[Trait("Database", "Mocked")]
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
               if ((evalCount > 3) || message.Contains($"{targetLevel:F1}"))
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

          // Scheduler Setup
                    // Virtual Time
          var vclock = new FakeTimeProvider();
          // init LAST TIME
          vclock.AdjustTime(DateTimeOffset.UtcNow);
          // Scheduler config
          var sched_opt = Options.Create(new SchedulerSettings
          {
               ReadingAt = "12:00:00",
               SchedulerResolution_s = 1,
               AlwaysTrigger = true
          });
          
          // For testing cancellelation
          var cts = new CancellationTokenSource();

          // Scheduler (vclock is not actually used in this scenario)
          var realScheduler = new Scheduler(sched_opt, vclock);
          var mockScheduler = new Mock<IScheduler>();
          // immediately cancel the CancellationToken
          mockScheduler.Setup(m => m.WaitAsync(It.IsAny<CancellationToken>()))
                    .Returns(() =>
                    {
                         // at first round, cancel the task
                         cts.Cancel();
                         return Task.CompletedTask;
                    }
          );
          // use the real implementation for CheckTrigger
          mockScheduler.Setup(m => m.CheckTrigger()).Returns (() =>
               realScheduler.CheckTrigger()
          );
          // Info about the scheduler, low test value but calling gets the coverage checked
          Console.WriteLine(realScheduler.ToString());

          // Component under test
          var monitoringService = new MonitoringService(logger, 
                                                       waterLevel, 
                                                       waterLevelParser, 
                                                       webReader, 
                                                       mockScheduler.Object,
                                                       service,
                                                       store);

          await monitoringService.StartAsync(cts.Token);
          await readingReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));
          await monitoringService.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));

          // use float variable to match CultureInfo with logging entry
          Assert.Contains(logger.Entries, e => e.Message.Contains($"{targetLevel:F1}"));

          // Add REST API Test with the existing setup

          // Mock version
          var version = new VersionInfo (
               FullVersion: "1.2.3-dev+none",
               Version: "1.2.3-dev"
          );

          // Mock WebServer and API
          await using var app = new TestWebServer(service, store, version);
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

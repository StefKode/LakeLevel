using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Net;
using Moq;

using LakeLevel.Model;
using LakeLevel.Storage;
using LakeLevel.Support;

/// <summary>
/// Verifies the HTTP API's response codes and serialized measurement/version data.
/// </summary>
namespace LakeLevel.Tests.API;

/// <summary>API test class</summary>
[Trait("Env", "Actions")]
public class APIUnitTests
{
     [Theory(DisplayName = "API Tests")] 
     // regular measurement call
     [InlineData(false, HttpStatusCode.OK, "/api/lakelevel", 
                    "", "", typeof(LakeLevelMeasurement))] 
     // regular measurement call, but lakelevel is null
     [InlineData(true, HttpStatusCode.NotFound, "/api/lakelevel", 
                    "", "", typeof(LakeLevelMeasurement))] 
     // call of non-existent API
     [InlineData(false, HttpStatusCode.NotFound, "/api/", 
                    "", "", typeof(LakeLevelMeasurement))] 
     // check version handling 
     [InlineData(false, HttpStatusCode.OK, "/api/version", 
                    "1.2.3-dev+full", "1.2.3-dev", typeof(VersionInfo))] 
     public async Task REST_API_LakeLevl_Tests(bool forceLakeLevelNull,
                                                  HttpStatusCode expStatus, 
                                                  string uri,
                                                  string fullVersion,
                                                  string Version,
                                                  Type targetType)
     {
          // Create test data
          var expectedLakeLevel = new LakeLevelMeasurement(
                                   Level: 1.2f,
                                   Time: DateTimeOffset.UtcNow);

          // Mock LakeLevel service
          var service = new Mock<ILakeLevelModel>();
          service.SetupGet(s => s.Measurement).Returns(forceLakeLevelNull?null:expectedLakeLevel);

          //Storage
          var dbOpts = new DbContextOptionsBuilder<RepoDbContext>()
                              .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
          var dbContext = new PooledDbContextFactory<RepoDbContext>(dbOpts);
          var store = new MeasurementStorage(dbContext);

          // create version record
          var targetVersion = new VersionInfo (
               FullVersion: fullVersion,
               Version: Version
          );

          // Mock WebServer and API
          await using var app = new TestWebServer(service.Object, store, targetVersion);
          await app.StartAppAsync();
          using var client = app.GetTestClient();

          Console.WriteLine(uri);

          // Get request per Theory
          using var response = await client.GetAsync(uri);
          Assert.Equal(expStatus, response.StatusCode);

          object expected = targetType switch
          {
               var t when t == typeof(LakeLevelMeasurement) => expectedLakeLevel,
               var t when t == typeof(VersionInfo) => targetVersion,
               _ => throw(new ArgumentException("uknown target type"))
          };

          if (response.StatusCode == HttpStatusCode.OK){ 
               var actual = await response.Content.ReadFromJsonAsync(targetType);
               Assert.Equal(expected, actual);
          } 
     } 
}

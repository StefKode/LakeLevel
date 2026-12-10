using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Net;
using Moq;

using LakeLevel.Model;
using LakeLevel.Storage;

namespace LakeLevel.Tests.API;

/// <summary>API test class</summary>
public class APIUnitTests
{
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
}

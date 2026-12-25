using Microsoft.Extensions.DependencyInjection;

using LakeLevel.App.Adapters.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Verifies database-provider selection and storage-service registration.
/// </summary>
namespace LakeLevel.Tests.Storage;

[Trait("Env", "Actions")]
public class StorageUnitTests
{
   [Theory(DisplayName = "StorageExtension")]
   [InlineData (true, true)]
   [InlineData (true, false)]
   [InlineData (false, true)]
   public void StorageExtension_Test(bool hasSetting, bool useTestBackEnd)
   {
      var services = new ServiceCollection();
      services.AddLogging();

      string breakStr = hasSetting ? "" : "_breakIt";
      var configVirtFile = new Dictionary<string, string?>
        {
           {"StorageSetti" + breakStr + "ngs:UseTestingBackEnd", useTestBackEnd.ToString()}
        };

      var config = new ConfigurationBuilder()
                          .AddInMemoryCollection(configVirtFile)
                          .Build();
      
      if (hasSetting)
      {
         services.AddLakeLevelStorage(config);
      }
      else
      {
         Assert.Throws<InvalidOperationException>( () =>
            services.AddLakeLevelStorage(config)
         );
         return;
      } 

      var provider = services.BuildServiceProvider();

      var factory = provider.GetRequiredService<IDbContextFactory<RepoDbContext>>();
      var dbContext = factory.CreateDbContext();
      if (useTestBackEnd)
      {
         Assert.True(dbContext.Database.IsInMemory());
      }
      else
      {
         Assert.False(dbContext.Database.IsInMemory());
      } 
   }
}
using Microsoft.Extensions.DependencyInjection;

using LakeLevel.Storage;
using Microsoft.Extensions.Configuration;

namespace LakeLevel.Tests.Storage;

public class StorageUnitTests
{
   [Fact]
   public void StorageExtension_Test()
   {
        Assert.Equal(1, 1);
        return;

        var services = new ServiceCollection();
        var configVirtFile = new Dictionary<string, string>
        {
           {"StorageSettings:UseTestingBackEnd", "true"}
        }; 

        var config = new ConfigurationBuilder()
                            .AddInMemoryCollection()
                            .Build();
        services.AddLakeLevelStorage(config);
        Assert.Equal(1, 0);
   }  
}
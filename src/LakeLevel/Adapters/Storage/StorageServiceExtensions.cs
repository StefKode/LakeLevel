using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

using LakeLevel.Adapters.Settings;

/// <summary>
/// Registers the configured database provider and measurement storage service.
/// </summary>
namespace LakeLevel.Adapters.Storage;

/// <summary> Constructs the Storage BackEnd and Access Object </summary>
public static class StorageServiceExtensions
{
        public static IServiceCollection AddLakeLevelStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var useTestBackEnd =  configuration.GetSection("StorageSettings").
                        Get<StorageSettings>()?.UseTestingBackEnd ?? 
                            throw new InvalidOperationException("StorageSettings missing");
        
        services.AddDbContextFactory<RepoDbContext>((services, options) =>
        {
            var logger = services.GetRequiredService<ILogger<Program>>();

            if (useTestBackEnd)
            {
                options.UseInMemoryDatabase("LakeLevel");
                logger.LogInformation("Enabled In-Memory DB for testing");
            } 
            else
            {
                options.UseNpgsql(configuration.GetConnectionString("Postgres"));
                logger.LogInformation("Enabled Postresql DB");
            } 
        }); 

        services.AddSingleton<MeasurementStorage>();
        services.AddHostedService<DbInitialize>();
        return services;
    }
}  
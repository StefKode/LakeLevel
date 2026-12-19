using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;

using LakeLevel.Application;

/// <summary>
/// Stores water-level measurements and defines their Entity Framework Core database model.
/// </summary>
namespace LakeLevel.Adapters.Storage;

/// <summary>
/// Main coordination class for measurement storage
/// It maps the REST API endpoints to storage or other objects (like version)
/// </summary>
public class MeasurementStorage(IDbContextFactory<RepoDbContext> dbContextFactory)
{
    private readonly IDbContextFactory<RepoDbContext> DbContextFactory = dbContextFactory;

    /// <summary> Store new measurement to DB BackEnd </summary>
    public async Task StoreMeasurementAsync(LakeLevelMeasurement measurement, float baseNN,
                                            CancellationToken cancellationToken = default)
    {
        await using var dbContext = await DbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.Add(new MeasurementEntity
        {
            Level = measurement.Level,
            Time  = measurement.Time,
            BaseNN= baseNN
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary> Get all measurements of a specifc age (timeSpan) </summary>
    public async IAsyncEnumerable<LakeLevelMeasurement> GetLastMeasurements(TimeSpan timeSpan,
                                      [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var dbContext = await DbContextFactory.CreateDbContextAsync(cancellationToken);
        var criterion = DateTimeOffset.UtcNow - timeSpan;

        // Query
        var measurements = dbContext.Measurements
                                    .AsNoTracking()                  // dont cache data in context
                                    .Where(m => m.Time > criterion)  // time criterion
                                    .OrderBy(m => m.Time)            // sequence order
                                    .Select(m => new LakeLevelMeasurement(m.Level, m.Time)); // convert
 
        // return stream of measurements
        await foreach (var measurement in measurements
                                    .AsAsyncEnumerable()
                                    .WithCancellation(cancellationToken))
        {
            yield return measurement;
        }
    } 
}
 
/// <summary> A measurement entry (DB presentation) </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class MeasurementEntity
{
    public int Id{get;set;} 
    public float Level{get;set;}
    public float BaseNN{get;set;}
    public DateTimeOffset Time{get;set;}
} 

/// <summary> Main EF DB management class </summary>
public class RepoDbContext(DbContextOptions<RepoDbContext> dbContextOptions) : 
                                                    DbContext(dbContextOptions)
{
    public DbSet<MeasurementEntity> Measurements => Set<MeasurementEntity>();
    
}
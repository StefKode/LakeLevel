using Microsoft.EntityFrameworkCore;

using LakeLevel.Model;

namespace LakeLevel.Storage;

/// <summary> Main coordination class for measurement storage </summary>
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
    public async Task<List<LakeLevelMeasurement>> GetLastMeasurements(TimeSpan timeSpan,
                                                    CancellationToken cancellationToken)
    {
        await using var dbContext = await DbContextFactory.CreateDbContextAsync(cancellationToken);
        var criterion = DateTimeOffset.Now - timeSpan;

        // TODO: start with plain list but use streaming later
        var measurements = await dbContext.Measurements
                                    .Where(m => m.Time > criterion)
                                    .Select(m => new LakeLevelMeasurement(m.Level, m.Time))
                                    .ToListAsync(cancellationToken);
        return measurements;
    }  
}
 
/// <summary> A measurement entry (DB presentation) </summary>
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
using Microsoft.EntityFrameworkCore;

using LakeLevel.Model;

namespace LakeLevel.Storage;

/// <summary> Main coordination class for measurement storage </summary>
public class MeasurementStorage(IDbContextFactory<RepoDbContext> dbContextFactory)
{
    private readonly IDbContextFactory<RepoDbContext> DbContextFactory = dbContextFactory;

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
}
 
/// <summary> A measurement entry </summary>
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
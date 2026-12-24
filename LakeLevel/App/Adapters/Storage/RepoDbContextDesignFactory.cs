using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LakeLevel.App.Adapters.Storage;

/// <summary>
/// This class is used by dotnet ef <commands> for migration tasks
/// What is does: It builds DbContextOptions for PostgreSQL with UseNpgsql(...) and a 
/// hard-coded connection string. It returns new RepoDbContext(options). The tools 
/// use that context to compare the model with the database and to generate the 
/// files in Migrations/, such as 20261215153750_InitialCreate.
/// </summary>
public class RepoDbContextDesignFactory
    : IDesignTimeDbContextFactory<RepoDbContext>
{
    public RepoDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
                                    .SetBasePath(Directory.GetCurrentDirectory())
                                    .AddJsonFile("appsettings.json", optional: false)
                                    .AddEnvironmentVariables()
                                    .AddCommandLine(args)
                                    .Build();
        var connectionString =
            configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException(
                "Postgres connection string missing");

        var options = new DbContextOptionsBuilder<RepoDbContext>()
                        .UseNpgsql(connectionString)
                        .Options;

        return new RepoDbContext(options);
    }
}
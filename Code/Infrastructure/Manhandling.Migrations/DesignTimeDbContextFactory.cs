using Manhandling.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Manhandling.Migrations;

/// <summary>
/// Used by EF Core tooling (dotnet ef migrations add ...) to create the DbContext at design time.
/// Connects to a local/dev Postgres instance via the MANHANDLING_CONNSTR environment variable,
/// or falls back to a conventional default.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ManhandlingDbContext>
{
    public ManhandlingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MANHANDLING_CONNSTR")
            ?? "Host=localhost;Port=5432;Database=manhandling;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<ManhandlingDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.GetName().Name);
        });

        return new ManhandlingDbContext(optionsBuilder.Options);
    }
}


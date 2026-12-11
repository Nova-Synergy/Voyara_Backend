using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Voyara.Infrastructure.Persistence;

/// <summary>
/// Design-time factory enabling <c>dotnet ef</c> migration tooling without requiring live host secrets or Redis.
/// </summary>
public sealed class VoyaraDbContextFactory : IDesignTimeDbContextFactory<VoyaraDbContext>
{
    /// <inheritdoc />
    public VoyaraDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("Database__ConnectionString")
            ?? "Server=localhost;Database=Voyara;Trusted_Connection=True;";

        var optionsBuilder = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer(connectionString, sql => sql.UseNetTopologySuite());

        return new VoyaraDbContext(optionsBuilder.Options);
    }
}

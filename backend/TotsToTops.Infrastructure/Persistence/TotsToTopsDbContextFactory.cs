namespace TotsToTops.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>Design-time factory so `dotnet ef migrations` works without running the WebApi host.</summary>
public sealed class TotsToTopsDbContextFactory : IDesignTimeDbContextFactory<TotsToTopsDbContext>
{
    public TotsToTopsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("TOTSTOTOPS_CONNECTION_STRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=TotsToTops;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<TotsToTopsDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(TotsToTopsDbContext).Assembly.FullName))
            .Options;

        return new TotsToTopsDbContext(options);
    }
}

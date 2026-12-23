using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hop.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<HopDbContext>
{
    public HopDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("HOP_DESIGN_CONNECTION")
                               ?? "Server=localhost,1433;Database=hopdb;User Id=sa;Password=Dev_Passw0rd!;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<HopDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new HopDbContext(options);
    }
}
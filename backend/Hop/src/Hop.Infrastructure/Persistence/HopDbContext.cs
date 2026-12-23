using Hop.Application.Abstractions;
using Hop.Domain.Links;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hop.Infrastructure.Persistence;

public sealed class HopDbContext(DbContextOptions<HopDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Link> Links => Set<Link>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HopDbContext).Assembly);

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateShortCode(ex))
        {
            throw new DuplicateShortCodeException(ex);
        }
    }

    // 2601 = duplicate key in unique index, 2627 = unique constraint violation.
    private static bool IsDuplicateShortCode(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 } sql
        && sql.Message.Contains(LinkConfiguration.CodeIndexName, StringComparison.Ordinal);
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Nexus.Infrastructure.Persistence;

/// <summary>Usado apenas pelas ferramentas do EF Core para gerar migrações.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NexusDbContext>
{
    public NexusDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<NexusDbContext>().UseSqlite("Data Source=design-time.db").Options);
}

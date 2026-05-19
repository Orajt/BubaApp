using NextStep.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace NextStep.Tests.Helpers;

public sealed class TestDbContextFactory(DbContextOptions<ApplicationDbContext> options) : IDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext() => new ApplicationDbContext(options);
}

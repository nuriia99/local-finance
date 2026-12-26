using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Persistence;

public sealed class LocalFinanceDbContext(DbContextOptions<LocalFinanceDbContext> options) : DbContext(options);

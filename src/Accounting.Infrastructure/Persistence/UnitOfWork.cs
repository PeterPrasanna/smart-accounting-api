
using Accounting.Application.Interfaces;

namespace Accounting.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AccountingDbContext _context;

    public UnitOfWork(AccountingDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}

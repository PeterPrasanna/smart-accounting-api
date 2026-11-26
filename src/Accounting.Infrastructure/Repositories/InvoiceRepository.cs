
using Accounting.Application.Interfaces;
using Accounting.Domain.Entities;
using Accounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AccountingDbContext _context;

    public InvoiceRepository(AccountingDbContext context)
    {
        _context = context;
    }

    public async Task<Invoice?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .Include(x => x.Lines)
            .Include(x => x.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Invoice>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .AsNoTracking()
            .Include(x => x.Lines)
            .Include(x => x.Payments)
            .AsSplitQuery()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNumberAsync(
        string invoiceNumber,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .AnyAsync(
                x => x.InvoiceNumber == invoiceNumber,
                cancellationToken);
    }

    public async Task AddAsync(
        Invoice invoice,
        CancellationToken cancellationToken = default)
    {
        await _context.Invoices
            .AddAsync(invoice, cancellationToken);
    }
}

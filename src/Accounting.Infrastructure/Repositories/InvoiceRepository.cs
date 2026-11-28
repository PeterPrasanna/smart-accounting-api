
using Accounting.Application.DTOs.Invoices;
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
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(
        IReadOnlyList<Invoice> Items,
        int TotalCount)> GetPagedAsync(
            InvoiceFilter filter,
            CancellationToken cancellationToken = default)
    {
        var query = _context.Invoices
            .AsNoTracking()
            .AsQueryable();

        if (filter.Status.HasValue)
        {
            query = query.Where(
                x => x.Status == filter.Status.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(
                x => x.CustomerId == filter.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();

            query = query.Where(
                x => x.InvoiceNumber.Contains(search));
        }

        if (filter.DueDateFrom.HasValue)
        {
            var from = filter.DueDateFrom.Value.Date;

            query = query.Where(x => x.DueDate >= from);
        }

        if (filter.DueDateTo.HasValue)
        {
            var to = filter.DueDateTo.Value.Date;

            query = query.Where(x => x.DueDate.Date <= to);
        }

        var totalCount = await query
            .CountAsync(cancellationToken);

        var items = await query
            .Include(x => x.Lines)
            .Include(x => x.Payments)
            .AsSplitQuery()
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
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

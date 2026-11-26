
using Accounting.Domain.Entities;
using Accounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Accounting.Infrastructure.Persistence.Seed;

public class DatabaseSeeder
{
    private readonly AccountingDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        AccountingDbContext context,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        if (await _context.Customers.AnyAsync(cancellationToken) ||
            await _context.Invoices.AnyAsync(cancellationToken))
        {
            _logger.LogInformation(
                "Database already contains data. Seeding skipped.");

            return;
        }

        _logger.LogInformation("Starting database seeding.");

        var customers = new List<Customer>
        {
            new("Tech Solutions", "contact@tech.example.com"),
            new("Digital Consulting", "contact@digital.example.com"),
            new("Cloud Services", "contact@cloud.example.com"),
            new("Data Analytics", "contact@data.example.com"),
            new("Software Factory", "contact@software.example.com")
        };

        var invoices = new List<Invoice>();

        var now = DateTime.UtcNow;

        for (var i = 0; i < 10; i++)
        {
            var customer = customers[i % customers.Count];

            var invoice = new Invoice(
                customer.Id,
                $"DEMO-{now.Year}-{i + 1:D4}",
                now.AddDays(30 + i));

            invoice.AddLine(
                "Backend development services",
                2 + i,
                150m,
                20m);

            invoice.AddLine(
                "Technical consulting",
                1,
                250m,
                20m);

            switch (i)
            {
                case 0:
                case 1:
                case 2:
                    // Draft invoices.
                    break;

                case 3:
                case 4:
                case 5:
                    invoice.Issue();
                    break;

                case 6:
                case 7:
                    invoice.Issue();

                    invoice.RegisterPayment(
                        Math.Round(
                            invoice.TotalIncludingTax / 2, 2),
                        PaymentMethod.BankTransfer);

                    break;

                case 8:
                    invoice.Issue();

                    invoice.RegisterPayment(
                        invoice.TotalIncludingTax,
                        PaymentMethod.BankTransfer);

                    break;

                case 9:
                    invoice.Cancel();
                    break;
            }

            invoices.Add(invoice);
        }

        await _context.Customers.AddRangeAsync(
            customers, cancellationToken);

        await _context.Invoices.AddRangeAsync(
            invoices, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Database seeded with {Customers} customers and {Invoices} invoices.",
            customers.Count,
            invoices.Count);
    }
}

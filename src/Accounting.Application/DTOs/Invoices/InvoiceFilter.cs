
using System.ComponentModel.DataAnnotations;
using Accounting.Domain.Enums;

namespace Accounting.Application.DTOs.Invoices;

public class InvoiceFilter
{
    [Range(1, 1_000_000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    [EnumDataType(typeof(InvoiceStatus))]
    public InvoiceStatus? Status { get; set; }

    public Guid? CustomerId { get; set; }

    [StringLength(50)]
    public string? Search { get; set; }

    public DateTime? DueDateFrom { get; set; }

    public DateTime? DueDateTo { get; set; }
}

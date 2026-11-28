
using System.ComponentModel.DataAnnotations;

namespace Accounting.Application.DTOs.Invoices;

public record CreateInvoiceRequest(
    Guid CustomerId,

    [Required]
    [StringLength(50)]
    string InvoiceNumber,

    DateTime DueDate);

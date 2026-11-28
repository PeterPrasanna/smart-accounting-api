
using Accounting.Application.DTOs.Common;
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;
using Accounting.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Accounting.Application.Security;

namespace Accounting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/invoices")]
[Produces("application/json")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;

    public InvoicesController(
        IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InvoiceSummaryDto>>> GetAll(
        [FromQuery] InvoiceFilter filter,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.GetAllAsync(
            filter, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.GetByIdAsync(
            id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(
        typeof(InvoiceDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> Create(
        [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var invoice = await _invoiceService.CreateAsync(
            request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = invoice.Id },
            invoice);
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> AddLine(
        Guid id,
        [FromBody] AddInvoiceLineRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.AddLineAsync(
            id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}/lines/{lineId:guid}")]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> RemoveLine(
        Guid id,
        Guid lineId,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.RemoveLineAsync(
            id, lineId, cancellationToken));
    }

    [HttpPost("{id:guid}/issue")]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> Issue(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.IssueAsync(
            id, cancellationToken));
    }

    [HttpPost("{id:guid}/payments")]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> RegisterPayment(
        Guid id,
        [FromBody] RegisterPaymentRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.RegisterPaymentAsync(
            id, request, cancellationToken));
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<ActionResult<IReadOnlyList<PaymentDto>>> GetPayments(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.GetPaymentsAsync(
            id, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = Roles.WriteAccess)]
    public async Task<ActionResult<InvoiceDto>> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _invoiceService.CancelAsync(
            id, cancellationToken));
    }
}

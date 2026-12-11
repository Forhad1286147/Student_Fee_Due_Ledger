using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.Interfaces.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost("{paymentId:guid}/reversal")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentDto>> Reverse(
        Guid paymentId,
        [FromBody] ReversePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var reversed = await _paymentService.ReversePaymentAsync(paymentId, request, idempotencyKey, ct);
        return Ok(reversed);
    }
}

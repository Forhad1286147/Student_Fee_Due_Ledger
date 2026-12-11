using StudentFeeLedger.Application.DTOs.Payments;

namespace StudentFeeLedger.Application.Interfaces.Services;

public interface IPaymentService
{
    Task<PaymentDto> TakePaymentAsync(
        Guid studentId,
        TakePaymentRequest request,
        string? idempotencyKey = null,
        CancellationToken ct = default);

    Task<PaymentDto> ReversePaymentAsync(
        Guid paymentId,
        ReversePaymentRequest request,
        string? idempotencyKey = null,
        CancellationToken ct = default);
}

using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Interfaces.Repositories;

public interface IPaymentRepository
{
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task<Guid?> GetStudentIdByPaymentIdAsync(Guid paymentId, CancellationToken ct = default);
    Task<Payment?> GetByIdWithDetailsAsync(Guid paymentId, CancellationToken ct = default);
    Task AddReversalAsync(PaymentReversal reversal, CancellationToken ct = default);
    Task<IReadOnlyList<Payment>> GetDailyPaymentsByBranchAsync(
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default);
    Task<IReadOnlyList<PaymentReversal>> GetDailyReversalsByPaymentBranchAsync(
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default);
}

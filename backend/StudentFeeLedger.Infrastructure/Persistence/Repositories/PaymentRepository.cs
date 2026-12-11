using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _dbContext;

    public PaymentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Payment payment, CancellationToken ct = default)
    {
        await _dbContext.Payments.AddAsync(payment, ct);
    }

    public async Task<Guid?> GetStudentIdByPaymentIdAsync(Guid paymentId, CancellationToken ct = default)
    {
        return await _dbContext.Payments
            .AsNoTracking()
            .Where(p => p.Id == paymentId)
            .Select(p => (Guid?)p.StudentId)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Payment?> GetByIdWithDetailsAsync(Guid paymentId, CancellationToken ct = default)
    {
        return await _dbContext.Payments
            .Include(p => p.Branch)
            .Include(p => p.Reversal)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);
    }

    public async Task AddReversalAsync(PaymentReversal reversal, CancellationToken ct = default)
    {
        await _dbContext.PaymentReversals.AddAsync(reversal, ct);
    }

    public async Task<IReadOnlyList<Payment>> GetDailyPaymentsByBranchAsync(
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default)
    {
        return await _dbContext.Payments
            .AsNoTracking()
            .Include(p => p.Student)
            .Include(p => p.Reversal)
            .Where(p => p.BranchId == branchId && p.ReceivedAt >= startUtc && p.ReceivedAt < endUtc)
            .OrderBy(p => p.ReceivedAt)
            .ThenBy(p => p.ReceiptNumber)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PaymentReversal>> GetDailyReversalsByPaymentBranchAsync(
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken ct = default)
    {
        return await _dbContext.PaymentReversals
            .AsNoTracking()
            .Include(r => r.Payment)
                .ThenInclude(p => p!.Student)
            .Where(r => r.Payment!.BranchId == branchId && r.ReversedAt >= startUtc && r.ReversedAt < endUtc)
            .OrderBy(r => r.ReversedAt)
            .ToListAsync(ct);
    }
}

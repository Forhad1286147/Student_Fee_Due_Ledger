using StudentFeeLedger.Application.DTOs.Reports;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Application.Services;

public sealed class ReportService : IReportService
{
    private readonly IBranchRepository _branchRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IStudentRepository _studentRepository;

    public ReportService(
        IBranchRepository branchRepository,
        IPaymentRepository paymentRepository,
        IStudentRepository studentRepository)
    {
        _branchRepository = branchRepository;
        _paymentRepository = paymentRepository;
        _studentRepository = studentRepository;
    }

    public async Task<DailyCollectionReportDto> GetDailyCollectionReportAsync(
        Guid branchId,
        DateOnly date,
        CancellationToken ct = default)
    {
        var branch = await _branchRepository.GetByIdAsync(branchId, ct)
            ?? throw new NotFoundException($"Branch '{branchId}' was not found.");

        var (startUtc, endUtc) = BangladeshTime.GetUtcRangeForDhakaDate(date);

        var payments = await _paymentRepository.GetDailyPaymentsByBranchAsync(branchId, startUtc, endUtc, ct);
        var reversals = await _paymentRepository.GetDailyReversalsByPaymentBranchAsync(branchId, startUtc, endUtc, ct);

        var paymentItems = payments.Select(p => new CollectionPaymentItemDto(
            p.Id,
            p.ReceiptNumber,
            p.StudentId,
            p.Student?.Name ?? string.Empty,
            p.Student?.Mobile ?? string.Empty,
            p.Amount,
            p.ReceivedAt,
            p.IsReversed)).ToList();

        var reversalItems = reversals.Select(r => new CollectionReversalItemDto(
            r.Id,
            r.PaymentId,
            r.Payment?.ReceiptNumber ?? string.Empty,
            r.Payment?.StudentId ?? Guid.Empty,
            r.Payment?.Student?.Name ?? string.Empty,
            r.Payment?.Amount ?? 0,
            r.Reason,
            r.ReversedAt,
            r.Payment?.ReceivedAt ?? DateTimeOffset.MinValue)).ToList();

        var totalCollected = paymentItems.Sum(p => p.Amount);
        var totalReversed = reversalItems.Sum(r => r.Amount);

        return new DailyCollectionReportDto(
            branch.Id,
            branch.Name,
            branch.BranchCode,
            date.ToString("yyyy-MM-dd"),
            totalCollected,
            totalReversed,
            totalCollected - totalReversed,
            paymentItems,
            reversalItems);
    }

    public async Task<BranchDueReportDto> GetBranchDueReportAsync(Guid branchId, CancellationToken ct = default)
    {
        var branch = await _branchRepository.GetByIdAsync(branchId, ct)
            ?? throw new NotFoundException($"Branch '{branchId}' was not found.");

        var programs = await _studentRepository.GetBranchDueBreakdownAsync(branchId, ct);

        return new BranchDueReportDto(
            branch.Id,
            branch.Name,
            branch.BranchCode,
            programs.Sum(p => p.StudentCount),
            programs.Sum(p => p.TotalPayable),
            programs.Sum(p => p.TotalPaid),
            programs.Sum(p => p.TotalDue),
            programs);
    }
}

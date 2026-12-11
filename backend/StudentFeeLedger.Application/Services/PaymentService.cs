using FluentValidation;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.Application.Services;

public sealed class PaymentService : IPaymentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IBranchReceiptCounterRepository _counterRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdempotencyService _idempotencyService;
    private readonly IClock _clock;
    private readonly IValidator<TakePaymentRequest> _takeValidator;
    private readonly IValidator<ReversePaymentRequest> _reverseValidator;

    public PaymentService(
        IStudentRepository studentRepository,
        IBranchRepository branchRepository,
        IPaymentRepository paymentRepository,
        IBranchReceiptCounterRepository counterRepository,
        IUnitOfWork unitOfWork,
        IIdempotencyService idempotencyService,
        IClock clock,
        IValidator<TakePaymentRequest> takeValidator,
        IValidator<ReversePaymentRequest> reverseValidator)
    {
        _studentRepository = studentRepository;
        _branchRepository = branchRepository;
        _paymentRepository = paymentRepository;
        _counterRepository = counterRepository;
        _unitOfWork = unitOfWork;
        _idempotencyService = idempotencyService;
        _clock = clock;
        _takeValidator = takeValidator;
        _reverseValidator = reverseValidator;
    }

    public async Task<PaymentDto> TakePaymentAsync(
        Guid studentId,
        TakePaymentRequest request,
        string? idempotencyKey = null,
        CancellationToken ct = default)
    {
        await _takeValidator.ValidateAndThrowAppAsync(request, ct);

        var now = _clock.UtcNow;
        var receivedAt = (request.ReceivedAt ?? now).ToUniversalTime();
        if (receivedAt > now)
        {
            throw new BusinessRuleException("Payment receivedAt timestamp cannot be in the future.", "FUTURE_RECEIVED_AT");
        }

        return await _idempotencyService.ExecuteAsync(
            $"payment:{studentId}",
            idempotencyKey,
            async token => await _unitOfWork.ExecuteInTransactionAsync(async txToken =>
            {
                // Lock the student row first so concurrent payments/reversals for this student serialize cleanly.
                var student = await _studentRepository.GetByIdForUpdateAsync(studentId, txToken)
                    ?? throw new NotFoundException($"Student '{studentId}' was not found.");

                var branch = await _branchRepository.GetByIdAsync(request.BranchId, txToken)
                    ?? throw new NotFoundException($"Branch '{request.BranchId}' was not found.");

                var totalActivePayments = await _studentRepository.GetActivePaymentsTotalAsync(studentId, txToken);
                var currentDue = student.CalculateDue(totalActivePayments);

                if (request.Amount > currentDue)
                {
                    throw new BusinessRuleException(
                        $"Payment amount ({request.Amount} Taka) exceeds remaining due ({currentDue} Taka).",
                        "OVERPAYMENT_NOT_ALLOWED");
                }

                // Allocate gapless 10-digit receipt number only after all validations pass.
                var nextSequence = await _counterRepository.IncrementAndGetNextSequenceAsync(branch.Id, txToken);
                var receiptNumber = ReceiptNumberFormatter.Format(branch.BranchCode, nextSequence);

                var payment = new Payment(
                    student.Id,
                    branch.Id,
                    request.Amount,
                    receiptNumber,
                    receivedAt,
                    _clock.UtcNow);

                await _paymentRepository.AddAsync(payment, txToken);
                await _unitOfWork.SaveChangesAsync(txToken);

                return MapToDto(payment, branch.Name, branch.BranchCode);
            }, token),
            ct);
    }

    public async Task<PaymentDto> ReversePaymentAsync(
        Guid paymentId,
        ReversePaymentRequest request,
        string? idempotencyKey = null,
        CancellationToken ct = default)
    {
        await _reverseValidator.ValidateAndThrowAppAsync(request, ct);

        return await _idempotencyService.ExecuteAsync(
            $"reversal:{paymentId}",
            idempotencyKey,
            async token => await _unitOfWork.ExecuteInTransactionAsync(async txToken =>
            {
                var studentId = await _paymentRepository.GetStudentIdByPaymentIdAsync(paymentId, txToken)
                    ?? throw new NotFoundException($"Payment '{paymentId}' was not found.");

                // Lock student row first to match TakePayment lock ordering and prevent concurrent student mutations.
                _ = await _studentRepository.GetByIdForUpdateAsync(studentId, txToken)
                    ?? throw new NotFoundException($"Student '{studentId}' was not found.");

                var payment = await _paymentRepository.GetByIdWithDetailsAsync(paymentId, txToken)
                    ?? throw new NotFoundException($"Payment '{paymentId}' was not found.");

                var reversal = payment.Reverse(request.Reason, _clock.UtcNow);
                await _paymentRepository.AddReversalAsync(reversal, txToken);
                await _unitOfWork.SaveChangesAsync(txToken);

                return MapToDto(
                    payment,
                    payment.Branch?.Name ?? string.Empty,
                    payment.Branch?.BranchCode ?? string.Empty);
            }, token),
            ct);
    }

    private static PaymentDto MapToDto(Payment p, string branchName, string branchCode) =>
        new(
            p.Id,
            p.StudentId,
            p.BranchId,
            branchName,
            branchCode,
            p.Amount,
            p.ReceiptNumber,
            p.ReceivedAt,
            p.IsReversed,
            p.Reversal is null
                ? null
                : new ReversalDto(p.Reversal.Id, p.Reversal.PaymentId, p.Reversal.Reason, p.Reversal.ReversedAt),
            p.CreatedAt);
}

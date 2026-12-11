namespace StudentFeeLedger.Application.DTOs.Payments;

public sealed record TakePaymentRequest(
    Guid BranchId,
    long Amount,
    DateTimeOffset? ReceivedAt = null);

public sealed record ReversePaymentRequest(string Reason);

public sealed record ReversalDto(
    Guid Id,
    Guid PaymentId,
    string Reason,
    DateTimeOffset ReversedAt);

public sealed record PaymentDto(
    Guid Id,
    Guid StudentId,
    Guid BranchId,
    string BranchName,
    string BranchCode,
    long Amount,
    string ReceiptNumber,
    DateTimeOffset ReceivedAt,
    bool IsReversed,
    ReversalDto? Reversal,
    DateTimeOffset CreatedAt);

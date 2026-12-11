namespace StudentFeeLedger.Application.DTOs.Reports;

public sealed record CollectionPaymentItemDto(
    Guid PaymentId,
    string ReceiptNumber,
    Guid StudentId,
    string StudentName,
    string StudentMobile,
    long Amount,
    DateTimeOffset ReceivedAt,
    bool IsReversed);

public sealed record CollectionReversalItemDto(
    Guid ReversalId,
    Guid PaymentId,
    string ReceiptNumber,
    Guid StudentId,
    string StudentName,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt,
    DateTimeOffset OriginalReceivedAt);

public sealed record DailyCollectionReportDto(
    Guid BranchId,
    string BranchName,
    string BranchCode,
    string Date,
    long TotalCollected,
    long TotalReversed,
    long NetCollection,
    IReadOnlyList<CollectionPaymentItemDto> Payments,
    IReadOnlyList<CollectionReversalItemDto> Reversals);

public sealed record ProgramDueBreakdownDto(
    Guid ProgramId,
    string ProgramName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue);

public sealed record BranchDueReportDto(
    Guid BranchId,
    string BranchName,
    string BranchCode,
    int TotalStudents,
    long TotalPayable,
    long TotalPaid,
    long TotalDue,
    IReadOnlyList<ProgramDueBreakdownDto> Programs);

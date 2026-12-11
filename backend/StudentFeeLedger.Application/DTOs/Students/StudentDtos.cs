using StudentFeeLedger.Application.DTOs.Payments;

namespace StudentFeeLedger.Application.DTOs.Students;

public sealed record EnrollStudentRequest(
    string Name,
    string Mobile,
    Guid BranchId,
    Guid ProgramId,
    IReadOnlyList<Guid> CourseIds,
    decimal DiscountPercent);

public sealed record EnrollmentCourseDto(
    Guid CourseId,
    string CourseName,
    long Fee);

public sealed record StudentSummaryDto(
    Guid Id,
    string Name,
    string Mobile,
    Guid BranchId,
    string BranchName,
    Guid ProgramId,
    string ProgramName,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTimeOffset CreatedAt);

public sealed record StudentLedgerDto(
    Guid Id,
    string Name,
    string Mobile,
    Guid BranchId,
    string BranchName,
    Guid ProgramId,
    string ProgramName,
    IReadOnlyList<EnrollmentCourseDto> Courses,
    long TotalFee,
    decimal DiscountPercent,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    IReadOnlyList<PaymentDto> Payments,
    DateTimeOffset CreatedAt);

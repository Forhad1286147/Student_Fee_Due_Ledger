using StudentFeeLedger.Application.DTOs.Reports;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Interfaces.Repositories;

public interface IStudentRepository
{
    Task AddAsync(Student student, CancellationToken ct = default);
    Task<IReadOnlyList<StudentSummaryDto>> GetSummariesAsync(string? search, Guid? branchId, CancellationToken ct = default);
    Task<Student?> GetLedgerByIdAsync(Guid studentId, CancellationToken ct = default);
    Task<Student?> GetByIdForUpdateAsync(Guid studentId, CancellationToken ct = default);
    Task<long> GetActivePaymentsTotalAsync(Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<ProgramDueBreakdownDto>> GetBranchDueBreakdownAsync(Guid branchId, CancellationToken ct = default);
}

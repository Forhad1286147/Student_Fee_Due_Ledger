using StudentFeeLedger.Application.DTOs.Students;

namespace StudentFeeLedger.Application.Interfaces.Services;

public interface IStudentService
{
    Task<StudentLedgerDto> EnrollAsync(EnrollStudentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<StudentSummaryDto>> GetAllAsync(string? search = null, Guid? branchId = null, CancellationToken ct = default);
    Task<StudentLedgerDto> GetByIdAsync(Guid studentId, CancellationToken ct = default);
}

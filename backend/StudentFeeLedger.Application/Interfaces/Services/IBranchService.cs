using StudentFeeLedger.Application.DTOs.Branches;

namespace StudentFeeLedger.Application.Interfaces.Services;

public interface IBranchService
{
    Task<BranchDto> CreateAsync(CreateBranchRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken ct = default);
}

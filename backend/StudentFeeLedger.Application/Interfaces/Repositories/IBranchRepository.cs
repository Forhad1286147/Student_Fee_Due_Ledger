using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Interfaces.Repositories;

public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken ct = default);
    Task<Branch?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByCodeAsync(string branchCode, CancellationToken ct = default);
    Task<string> GetNextAvailableBranchCodeAsync(CancellationToken ct = default);
    Task AddAsync(Branch branch, CancellationToken ct = default);
}

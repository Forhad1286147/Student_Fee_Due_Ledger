namespace StudentFeeLedger.Application.Interfaces.Repositories;

public interface IBranchReceiptCounterRepository
{
    Task<long> IncrementAndGetNextSequenceAsync(Guid branchId, CancellationToken ct = default);
}

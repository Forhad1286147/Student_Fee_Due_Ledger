using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class BranchRepository : IBranchRepository
{
    private readonly AppDbContext _dbContext;

    public BranchRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken ct = default)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .OrderBy(b => b.BranchCode)
            .ToListAsync(ct);
    }

    public async Task<Branch?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<bool> ExistsByCodeAsync(string branchCode, CancellationToken ct = default)
    {
        return await _dbContext.Branches
            .AnyAsync(b => b.BranchCode == branchCode, ct);
    }

    public async Task<string> GetNextAvailableBranchCodeAsync(CancellationToken ct = default)
    {
        var existingCodes = await _dbContext.Branches
            .AsNoTracking()
            .Select(b => b.BranchCode)
            .ToListAsync(ct);

        var usedNumbers = existingCodes
            .Select(c => int.TryParse(c, out var n) ? n : 0)
            .Where(n => n > 0)
            .ToHashSet();

        for (var i = 1; i <= ReceiptNumberFormatter.MaxBranchCodeNumber; i++)
        {
            if (!usedNumbers.Contains(i))
            {
                return ReceiptNumberFormatter.FormatBranchCode(i);
            }
        }

        throw new BusinessRuleException("Maximum branch code limit (999) has been reached.");
    }

    public async Task AddAsync(Branch branch, CancellationToken ct = default)
    {
        await _dbContext.Branches.AddAsync(branch, ct);
    }
}

using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Application.DTOs.Reports;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class StudentRepository : IStudentRepository
{
    private readonly AppDbContext _dbContext;

    public StudentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Student student, CancellationToken ct = default)
    {
        await _dbContext.Students.AddAsync(student, ct);
    }

    public async Task<IReadOnlyList<StudentSummaryDto>> GetSummariesAsync(
        string? search,
        Guid? branchId,
        CancellationToken ct = default)
    {
        var query = _dbContext.Students.AsNoTracking();

        if (branchId.HasValue)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Name, pattern) ||
                EF.Functions.ILike(s.Mobile, pattern));
        }

        return await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new StudentSummaryDto(
                s.Id,
                s.Name,
                s.Mobile,
                s.BranchId,
                s.Branch!.Name,
                s.ProgramId,
                s.Program!.Name,
                s.TotalPayable,
                s.Payments.Where(p => p.Reversal == null).Sum(p => (long?)p.Amount) ?? 0L,
                s.TotalPayable - (s.Payments.Where(p => p.Reversal == null).Sum(p => (long?)p.Amount) ?? 0L),
                s.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<Student?> GetLedgerByIdAsync(Guid studentId, CancellationToken ct = default)
    {
        return await _dbContext.Students
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Program)
            .Include(s => s.EnrollmentCourses)
            .Include(s => s.Payments)
                .ThenInclude(p => p.Branch)
            .Include(s => s.Payments)
                .ThenInclude(p => p.Reversal)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == studentId, ct);
    }

    public async Task<Student?> GetByIdForUpdateAsync(Guid studentId, CancellationToken ct = default)
    {
        return await _dbContext.Students
            .FromSqlInterpolated($"SELECT * FROM students WHERE id = {studentId} FOR UPDATE")
            .FirstOrDefaultAsync(ct);
    }

    public async Task<long> GetActivePaymentsTotalAsync(Guid studentId, CancellationToken ct = default)
    {
        return await _dbContext.Payments
            .Where(p => p.StudentId == studentId && p.Reversal == null)
            .SumAsync(p => (long?)p.Amount, ct) ?? 0L;
    }

    public async Task<IReadOnlyList<ProgramDueBreakdownDto>> GetBranchDueBreakdownAsync(
        Guid branchId,
        CancellationToken ct = default)
    {
        var rows = await _dbContext.Students
            .AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .Select(s => new
            {
                s.ProgramId,
                ProgramName = s.Program!.Name,
                s.TotalPayable,
                Paid = s.Payments.Where(p => p.Reversal == null).Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => new { r.ProgramId, r.ProgramName })
            .OrderBy(g => g.Key.ProgramName)
            .Select(g =>
            {
                var payable = g.Sum(x => x.TotalPayable);
                var paid = g.Sum(x => x.Paid);
                return new ProgramDueBreakdownDto(
                    g.Key.ProgramId,
                    g.Key.ProgramName,
                    g.Count(),
                    payable,
                    paid,
                    payable - paid);
            })
            .ToList();
    }
}

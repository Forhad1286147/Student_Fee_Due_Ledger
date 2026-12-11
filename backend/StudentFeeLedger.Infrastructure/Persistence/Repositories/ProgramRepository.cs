using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class ProgramRepository : IProgramRepository
{
    private readonly AppDbContext _dbContext;

    public ProgramRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TrainingProgram>> GetAllWithCoursesAsync(CancellationToken ct = default)
    {
        return await _dbContext.Programs
            .AsNoTracking()
            .Include(p => p.Courses)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<TrainingProgram?> GetByIdWithCoursesAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbContext.Programs
            .Include(p => p.Courses)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task AddAsync(TrainingProgram program, CancellationToken ct = default)
    {
        await _dbContext.Programs.AddAsync(program, ct);
    }
}

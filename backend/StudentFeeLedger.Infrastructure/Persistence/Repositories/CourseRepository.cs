using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Repositories;

public sealed class CourseRepository : ICourseRepository
{
    private readonly AppDbContext _dbContext;

    public CourseRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Course?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbContext.Courses
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<Course>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default)
    {
        return await _dbContext.Courses
            .Where(c => ids.Contains(c.Id))
            .ToListAsync(ct);
    }
}

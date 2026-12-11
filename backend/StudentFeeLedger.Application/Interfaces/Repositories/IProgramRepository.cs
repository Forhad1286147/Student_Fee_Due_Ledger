using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Interfaces.Repositories;

public interface IProgramRepository
{
    Task<IReadOnlyList<TrainingProgram>> GetAllWithCoursesAsync(CancellationToken ct = default);
    Task<TrainingProgram?> GetByIdWithCoursesAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(TrainingProgram program, CancellationToken ct = default);
}

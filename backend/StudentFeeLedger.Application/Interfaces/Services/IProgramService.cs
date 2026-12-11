using StudentFeeLedger.Application.DTOs.Programs;

namespace StudentFeeLedger.Application.Interfaces.Services;

public interface IProgramService
{
    Task<ProgramDto> CreateAsync(CreateProgramRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ProgramDto>> GetAllAsync(CancellationToken ct = default);
    Task<CourseDto> UpdateCourseFeeAsync(Guid courseId, UpdateCourseFeeRequest request, CancellationToken ct = default);
}

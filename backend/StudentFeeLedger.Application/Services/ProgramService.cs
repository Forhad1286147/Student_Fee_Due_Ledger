using FluentValidation;
using StudentFeeLedger.Application.Common;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Application.Services;

public sealed class ProgramService : IProgramService
{
    private readonly IProgramRepository _programRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly IClock _clock;
    private readonly IValidator<CreateProgramRequest> _createValidator;
    private readonly IValidator<UpdateCourseFeeRequest> _updateFeeValidator;

    public ProgramService(
        IProgramRepository programRepository,
        ICourseRepository courseRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        IClock clock,
        IValidator<CreateProgramRequest> createValidator,
        IValidator<UpdateCourseFeeRequest> updateFeeValidator)
    {
        _programRepository = programRepository;
        _courseRepository = courseRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _clock = clock;
        _createValidator = createValidator;
        _updateFeeValidator = updateFeeValidator;
    }

    public async Task<ProgramDto> CreateAsync(CreateProgramRequest request, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAppAsync(request, ct);

        var program = new TrainingProgram(request.Name, request.Description);
        foreach (var courseReq in request.Courses)
        {
            program.AddCourse(courseReq.Name, courseReq.Fee);
        }

        await _programRepository.AddAsync(program, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(CacheKeys.ProgramsAll, ct);

        return MapToDto(program);
    }

    public async Task<IReadOnlyList<ProgramDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _cacheService.GetOrSetAsync(
            CacheKeys.ProgramsAll,
            async token =>
            {
                var programs = await _programRepository.GetAllWithCoursesAsync(token);
                return (IReadOnlyList<ProgramDto>)programs.Select(MapToDto).ToList();
            },
            CacheKeys.CatalogTtl,
            ct);
    }

    public async Task<CourseDto> UpdateCourseFeeAsync(
        Guid courseId,
        UpdateCourseFeeRequest request,
        CancellationToken ct = default)
    {
        await _updateFeeValidator.ValidateAndThrowAppAsync(request, ct);

        var course = await _courseRepository.GetByIdAsync(courseId, ct)
            ?? throw new NotFoundException($"Course '{courseId}' was not found.");

        course.UpdateFee(request.Fee, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(CacheKeys.ProgramsAll, ct);

        return MapCourseToDto(course);
    }

    private static ProgramDto MapToDto(TrainingProgram p) =>
        new(
            p.Id,
            p.Name,
            p.Description,
            p.Courses.OrderBy(c => c.CreatedAt).Select(MapCourseToDto).ToList(),
            p.CreatedAt);

    private static CourseDto MapCourseToDto(Course c) =>
        new(c.Id, c.ProgramId, c.Name, c.Fee, c.CreatedAt, c.UpdatedAt);
}

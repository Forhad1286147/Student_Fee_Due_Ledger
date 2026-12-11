namespace StudentFeeLedger.Application.DTOs.Programs;

public sealed record CreateCourseItemRequest(string Name, long Fee);

public sealed record CreateProgramRequest(
    string Name,
    string? Description,
    IReadOnlyList<CreateCourseItemRequest> Courses);

public sealed record UpdateCourseFeeRequest(long Fee);

public sealed record CourseDto(
    Guid Id,
    Guid ProgramId,
    string Name,
    long Fee,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record ProgramDto(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<CourseDto> Courses,
    DateTimeOffset CreatedAt);

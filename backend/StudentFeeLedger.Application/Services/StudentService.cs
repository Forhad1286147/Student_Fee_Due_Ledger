using FluentValidation;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Application.Services;

public sealed class StudentService : IStudentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IProgramRepository _programRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<EnrollStudentRequest> _validator;

    public StudentService(
        IStudentRepository studentRepository,
        IBranchRepository branchRepository,
        IProgramRepository programRepository,
        ICourseRepository courseRepository,
        IUnitOfWork unitOfWork,
        IValidator<EnrollStudentRequest> validator)
    {
        _studentRepository = studentRepository;
        _branchRepository = branchRepository;
        _programRepository = programRepository;
        _courseRepository = courseRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<StudentLedgerDto> EnrollAsync(EnrollStudentRequest request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAppAsync(request, ct);

        var branch = await _branchRepository.GetByIdAsync(request.BranchId, ct)
            ?? throw new NotFoundException($"Branch '{request.BranchId}' was not found.");

        var program = await _programRepository.GetByIdWithCoursesAsync(request.ProgramId, ct)
            ?? throw new NotFoundException($"Program '{request.ProgramId}' was not found.");

        var selectedCourses = await _courseRepository.GetByIdsAsync(request.CourseIds, ct);
        if (selectedCourses.Count != request.CourseIds.Count)
        {
            var foundIds = selectedCourses.Select(c => c.Id).ToHashSet();
            var missing = request.CourseIds.First(id => !foundIds.Contains(id));
            throw new NotFoundException($"Course '{missing}' was not found.");
        }

        if (selectedCourses.Any(c => c.ProgramId != program.Id))
        {
            throw new BusinessRuleException("All selected courses must belong to the chosen program.");
        }

        var student = Student.Enroll(
            request.Name,
            request.Mobile,
            branch.Id,
            program.Id,
            selectedCourses,
            request.DiscountPercent);

        await _studentRepository.AddAsync(student, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return MapToLedgerDto(student, branch.Name, program.Name);
    }

    public async Task<IReadOnlyList<StudentSummaryDto>> GetAllAsync(
        string? search = null,
        Guid? branchId = null,
        CancellationToken ct = default)
    {
        return await _studentRepository.GetSummariesAsync(search?.Trim(), branchId, ct);
    }

    public async Task<StudentLedgerDto> GetByIdAsync(Guid studentId, CancellationToken ct = default)
    {
        var student = await _studentRepository.GetLedgerByIdAsync(studentId, ct)
            ?? throw new NotFoundException($"Student '{studentId}' was not found.");

        return MapToLedgerDto(
            student,
            student.Branch?.Name ?? string.Empty,
            student.Program?.Name ?? string.Empty);
    }

    private static StudentLedgerDto MapToLedgerDto(Student student, string branchName, string programName)
    {
        var payments = student.Payments
            .OrderBy(p => p.ReceivedAt)
            .ThenBy(p => p.CreatedAt)
            .Select(p => new PaymentDto(
                p.Id,
                p.StudentId,
                p.BranchId,
                p.Branch?.Name ?? string.Empty,
                p.Branch?.BranchCode ?? string.Empty,
                p.Amount,
                p.ReceiptNumber,
                p.ReceivedAt,
                p.IsReversed,
                p.Reversal is null
                    ? null
                    : new ReversalDto(p.Reversal.Id, p.Reversal.PaymentId, p.Reversal.Reason, p.Reversal.ReversedAt),
                p.CreatedAt))
            .ToList();

        var totalPaid = student.Payments
            .Where(p => !p.IsReversed)
            .Sum(p => p.Amount);

        var due = student.CalculateDue(totalPaid);

        var courses = student.EnrollmentCourses
            .Select(ec => new EnrollmentCourseDto(ec.CourseId, ec.CourseNameSnapshot, ec.CourseFeeSnapshot))
            .ToList();

        return new StudentLedgerDto(
            student.Id,
            student.Name,
            student.Mobile,
            student.BranchId,
            branchName,
            student.ProgramId,
            programName,
            courses,
            student.TotalFee,
            student.DiscountPercent,
            student.TotalDiscount,
            student.TotalPayable,
            totalPaid,
            due,
            payments,
            student.CreatedAt);
    }
}

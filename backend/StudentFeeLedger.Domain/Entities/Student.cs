using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.Domain.Entities;

public class Student : BaseEntity
{
    private readonly List<EnrollmentCourse> _enrollmentCourses = [];
    private readonly List<Payment> _payments = [];

    public string Name { get; private set; } = string.Empty;
    public string Mobile { get; private set; } = string.Empty;
    public Guid BranchId { get; private set; }
    public Guid ProgramId { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public long TotalFee { get; private set; }
    public long TotalDiscount { get; private set; }
    public long TotalPayable { get; private set; }

    public Branch? Branch { get; private set; }
    public TrainingProgram? Program { get; private set; }
    public IReadOnlyCollection<EnrollmentCourse> EnrollmentCourses => _enrollmentCourses.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    private Student() { }

    public static Student Enroll(
        string name,
        string mobile,
        Guid branchId,
        Guid programId,
        IReadOnlyCollection<Course> selectedCourses,
        decimal discountPercent)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Student name is required.");
        }

        if (string.IsNullOrWhiteSpace(mobile))
        {
            throw new BusinessRuleException("Student mobile number is required.");
        }

        if (selectedCourses is null || selectedCourses.Count == 0)
        {
            throw new BusinessRuleException("At least one course must be selected for enrollment.");
        }

        if (selectedCourses.Any(c => c.ProgramId != programId))
        {
            throw new BusinessRuleException("All selected courses must belong to the chosen program.");
        }

        var totalFee = selectedCourses.Sum(c => c.Fee);
        var totalDiscount = FeeCalculator.CalculateDiscount(totalFee, discountPercent);
        var totalPayable = FeeCalculator.CalculatePayable(totalFee, totalDiscount);

        var student = new Student
        {
            Name = name.Trim(),
            Mobile = mobile.Trim(),
            BranchId = branchId,
            ProgramId = programId,
            DiscountPercent = discountPercent,
            TotalFee = totalFee,
            TotalDiscount = totalDiscount,
            TotalPayable = totalPayable
        };

        foreach (var course in selectedCourses)
        {
            student._enrollmentCourses.Add(new EnrollmentCourse(
                student.Id,
                course.Id,
                course.Name,
                course.Fee));
        }

        return student;
    }

    public long CalculateDue(long totalNonReversedPayments)
    {
        return FeeCalculator.CalculateDue(TotalPayable, totalNonReversedPayments);
    }
}

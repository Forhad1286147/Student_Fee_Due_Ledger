using FluentValidation;
using StudentFeeLedger.Application.DTOs.Students;

namespace StudentFeeLedger.Application.Validators;

public sealed class EnrollStudentRequestValidator : AbstractValidator<EnrollStudentRequest>
{
    public EnrollStudentRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Student name is required.")
            .MaximumLength(150).WithMessage("Student name cannot exceed 150 characters.");

        RuleFor(x => x.Mobile)
            .NotEmpty().WithMessage("Mobile number is required.")
            .MaximumLength(30).WithMessage("Mobile number cannot exceed 30 characters.");

        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("BranchId is required.");

        RuleFor(x => x.ProgramId)
            .NotEmpty().WithMessage("ProgramId is required.");

        RuleFor(x => x.CourseIds)
            .NotEmpty().WithMessage("At least one course must be selected.")
            .Must(ids => ids is not null && ids.Distinct().Count() == ids.Count)
            .WithMessage("Duplicate course IDs are not allowed.");

        RuleFor(x => x.DiscountPercent)
            .InclusiveBetween(0m, 100m).WithMessage("Discount percent must be between 0 and 100.")
            .Must(d => decimal.Round(d, 2) == d)
            .WithMessage("Discount percent can have at most 2 decimal places.");
    }
}

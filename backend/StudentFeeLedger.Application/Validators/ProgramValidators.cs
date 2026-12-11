using FluentValidation;
using StudentFeeLedger.Application.DTOs.Programs;

namespace StudentFeeLedger.Application.Validators;

public sealed class CreateProgramRequestValidator : AbstractValidator<CreateProgramRequest>
{
    public CreateProgramRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Program name is required.")
            .MaximumLength(200).WithMessage("Program name cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");

        RuleFor(x => x.Courses)
            .NotEmpty().WithMessage("At least one course is required when creating a program.");

        RuleForEach(x => x.Courses).ChildRules(course =>
        {
            course.RuleFor(c => c.Name)
                .NotEmpty().WithMessage("Course name is required.")
                .MaximumLength(150).WithMessage("Course name cannot exceed 150 characters.");

            course.RuleFor(c => c.Fee)
                .GreaterThan(0).WithMessage("Course fee must be greater than 0 Taka.");
        });
    }
}

public sealed class UpdateCourseFeeRequestValidator : AbstractValidator<UpdateCourseFeeRequest>
{
    public UpdateCourseFeeRequestValidator()
    {
        RuleFor(x => x.Fee)
            .GreaterThan(0).WithMessage("Course fee must be greater than 0 Taka.");
    }
}

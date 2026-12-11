using FluentValidation;
using StudentFeeLedger.Application.DTOs.Branches;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.Application.Validators;

public sealed class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Branch name is required.")
            .MaximumLength(150).WithMessage("Branch name cannot exceed 150 characters.");

        RuleFor(x => x.BranchCode)
            .Must(code => code is null || ReceiptNumberFormatter.IsValidBranchCode(code.Trim()))
            .WithMessage("Branch code must be 3 digits between 001 and 999.");

        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address cannot exceed 300 characters.");
    }
}

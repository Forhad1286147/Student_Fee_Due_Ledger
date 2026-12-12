using FluentValidation;
using StudentFeeLedger.Application.DTOs.Payments;

namespace StudentFeeLedger.Application.Validators;

public sealed class TakePaymentRequestValidator : AbstractValidator<TakePaymentRequest>
{
    public TakePaymentRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("BranchId is required.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Payment amount must be greater than 0 Taka.");
    }
}

public sealed class ReversePaymentRequestValidator : AbstractValidator<ReversePaymentRequest>
{
    public ReversePaymentRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reversal reason is required.")
            .MaximumLength(500).WithMessage("Reversal reason cannot exceed 500 characters.")
            .Must(reason => !string.IsNullOrWhiteSpace(reason) && reason.Any(char.IsLetter))
            .WithMessage("Reversal reason must describe the mistake in words (not just numbers).");
    }
}

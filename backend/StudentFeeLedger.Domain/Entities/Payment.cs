using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid StudentId { get; private set; }
    public Guid BranchId { get; private set; }
    public long Amount { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAt { get; private set; }

    public Student? Student { get; private set; }
    public Branch? Branch { get; private set; }
    public PaymentReversal? Reversal { get; private set; }

    public bool IsReversed => Reversal is not null;

    private Payment() { }

    public Payment(
        Guid studentId,
        Guid branchId,
        long amount,
        string receiptNumber,
        DateTimeOffset receivedAt,
        DateTimeOffset currentUtcNow)
    {
        if (amount <= 0)
        {
            throw new BusinessRuleException("Payment amount must be greater than 0.");
        }

        if (receivedAt > currentUtcNow)
        {
            throw new BusinessRuleException("Payment receivedAt timestamp cannot be in the future.", "FUTURE_RECEIVED_AT");
        }

        if (string.IsNullOrWhiteSpace(receiptNumber) || receiptNumber.Length != 10)
        {
            throw new BusinessRuleException("Receipt number must be 10 digits.");
        }

        StudentId = studentId;
        BranchId = branchId;
        Amount = amount;
        ReceiptNumber = receiptNumber;
        ReceivedAt = receivedAt.ToUniversalTime();
    }

    public PaymentReversal Reverse(string reason, DateTimeOffset reversedAt)
    {
        if (Reversal is not null)
        {
            throw new ConflictException($"Payment '{ReceiptNumber}' has already been reversed.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessRuleException("Reversal reason is required.");
        }

        Reversal = new PaymentReversal(Id, reason.Trim(), reversedAt.ToUniversalTime());
        return Reversal;
    }
}

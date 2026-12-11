using StudentFeeLedger.Domain.Common;

namespace StudentFeeLedger.Domain.Entities;

public class PaymentReversal : BaseEntity
{
    public Guid PaymentId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset ReversedAt { get; private set; }

    public Payment? Payment { get; private set; }

    private PaymentReversal() { }

    public PaymentReversal(Guid paymentId, string reason, DateTimeOffset reversedAt)
    {
        PaymentId = paymentId;
        Reason = reason;
        ReversedAt = reversedAt.ToUniversalTime();
    }
}

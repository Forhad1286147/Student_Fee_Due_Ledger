namespace StudentFeeLedger.Domain.Entities;

public class BranchReceiptCounter
{
    public Guid BranchId { get; private set; }
    public long LastSequence { get; private set; }

    public Branch? Branch { get; private set; }

    private BranchReceiptCounter() { }

    public BranchReceiptCounter(Guid branchId, long lastSequence = 0)
    {
        BranchId = branchId;
        LastSequence = lastSequence;
    }
}

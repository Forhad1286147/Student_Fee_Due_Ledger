using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.Domain.Entities;

public class Branch : BaseEntity
{
    private readonly List<Student> _enrolledStudents = [];
    private readonly List<Payment> _payments = [];

    public string Name { get; private set; } = string.Empty;
    public string BranchCode { get; private set; } = string.Empty;
    public string? Address { get; private set; }

    public BranchReceiptCounter? ReceiptCounter { get; private set; }
    public IReadOnlyCollection<Student> EnrolledStudents => _enrolledStudents.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    private Branch() { }

    public Branch(string name, string branchCode, string? address = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Branch name is required.");
        }

        if (!ReceiptNumberFormatter.IsValidBranchCode(branchCode))
        {
            throw new BusinessRuleException("Branch code must be 3 digits between 001 and 999.");
        }

        Name = name.Trim();
        BranchCode = branchCode;
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        ReceiptCounter = new BranchReceiptCounter(Id);
    }
}

using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Domain.Entities;

public class Course : BaseEntity
{
    public Guid ProgramId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public long Fee { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public TrainingProgram? Program { get; private set; }

    private Course() { }

    public Course(Guid programId, string name, long fee)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Course name is required.");
        }

        if (fee <= 0)
        {
            throw new BusinessRuleException("Course fee must be greater than 0.");
        }

        ProgramId = programId;
        Name = name.Trim();
        Fee = fee;
    }

    public void UpdateFee(long newFee, DateTimeOffset updatedAt)
    {
        if (newFee <= 0)
        {
            throw new BusinessRuleException("Course fee must be greater than 0.");
        }

        Fee = newFee;
        UpdatedAt = updatedAt;
    }
}

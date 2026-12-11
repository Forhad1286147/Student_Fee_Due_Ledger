using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Domain.Entities;

public class TrainingProgram : BaseEntity
{
    private readonly List<Course> _courses = [];

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public IReadOnlyCollection<Course> Courses => _courses.AsReadOnly();

    private TrainingProgram() { }

    public TrainingProgram(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Program name is required.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public Course AddCourse(string name, long fee)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Course name is required.");
        }

        var trimmedName = name.Trim();
        if (_courses.Any(c => string.Equals(c.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Duplicate course '{trimmedName}' in the same program.");
        }

        var course = new Course(Id, trimmedName, fee);
        _courses.Add(course);
        return course;
    }
}

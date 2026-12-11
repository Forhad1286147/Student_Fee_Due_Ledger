using StudentFeeLedger.Domain.Common;

namespace StudentFeeLedger.Domain.Entities;

/// <summary>
/// Immutable snapshot of a course and its fee at the moment of student admission.
/// Ensures subsequent course fee changes never affect already-enrolled students.
/// </summary>
public class EnrollmentCourse : BaseEntity
{
    public Guid StudentId { get; private set; }
    public Guid CourseId { get; private set; }
    public string CourseNameSnapshot { get; private set; } = string.Empty;
    public long CourseFeeSnapshot { get; private set; }

    public Student? Student { get; private set; }
    public Course? Course { get; private set; }

    private EnrollmentCourse() { }

    public EnrollmentCourse(Guid studentId, Guid courseId, string courseNameSnapshot, long courseFeeSnapshot)
    {
        StudentId = studentId;
        CourseId = courseId;
        CourseNameSnapshot = courseNameSnapshot;
        CourseFeeSnapshot = courseFeeSnapshot;
    }
}

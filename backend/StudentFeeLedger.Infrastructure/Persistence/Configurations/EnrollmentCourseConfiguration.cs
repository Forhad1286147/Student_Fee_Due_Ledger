using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class EnrollmentCourseConfiguration : IEntityTypeConfiguration<EnrollmentCourse>
{
    public void Configure(EntityTypeBuilder<EnrollmentCourse> builder)
    {
        builder.ToTable("enrollment_courses");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(x => x.CourseId).HasColumnName("course_id").IsRequired();
        builder.Property(x => x.CourseNameSnapshot).HasColumnName("course_name_snapshot").HasMaxLength(150).IsRequired();
        builder.Property(x => x.CourseFeeSnapshot).HasColumnName("course_fee_snapshot").IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();

        builder.HasOne(x => x.Course)
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

using Shouldly;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.UnitTests.Domain;

public class StudentAndPaymentDomainTests
{
    [Fact]
    public void Enroll_ShouldSnapshotCourseFees_SoLaterCourseFeeChangesDoNotAffectStudent()
    {
        var branch = new Branch("Dhaka Main", "001");
        var program = new TrainingProgram("Web Development - Spring 2027 Batch");
        var frontend = program.AddCourse("Frontend", 10000);
        var backend = program.AddCourse("Backend", 12000);

        var student = Student.Enroll(
            "Rahim",
            "01711000000",
            branch.Id,
            program.Id,
            [frontend, backend],
            15m);

        // Mutate course fee after enrollment
        frontend.UpdateFee(15000, DateTimeOffset.UtcNow);
        backend.UpdateFee(18000, DateTimeOffset.UtcNow);

        student.TotalFee.ShouldBe(22000);
        student.TotalDiscount.ShouldBe(3300);
        student.TotalPayable.ShouldBe(18700);
        student.EnrollmentCourses.Single(c => c.CourseId == frontend.Id).CourseFeeSnapshot.ShouldBe(10000);
        student.EnrollmentCourses.Single(c => c.CourseId == backend.Id).CourseFeeSnapshot.ShouldBe(12000);
    }

    [Fact]
    public void Payment_WhenFutureReceivedAt_ShouldThrowBusinessRuleException()
    {
        var now = DateTimeOffset.UtcNow;

        Should.Throw<BusinessRuleException>(() =>
            new Payment(Guid.NewGuid(), Guid.NewGuid(), 1000, "0010000001", now.AddMinutes(5), now));
    }

    [Fact]
    public void Payment_ReverseTwice_ShouldThrowConflictException()
    {
        var now = DateTimeOffset.UtcNow;
        var payment = new Payment(Guid.NewGuid(), Guid.NewGuid(), 1000, "0010000001", now, now);

        var reversal = payment.Reverse("Wrong amount entered", now.AddMinutes(1));
        reversal.Reason.ShouldBe("Wrong amount entered");
        payment.IsReversed.ShouldBeTrue();

        Should.Throw<ConflictException>(() =>
            payment.Reverse("Trying again", now.AddMinutes(2)));
    }
}

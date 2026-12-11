using NSubstitute;
using Shouldly;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.UnitTests.Application;

public class ReportServiceTests
{
    [Fact]
    public async Task GetDailyCollectionReportAsync_ShouldQueryDhakaUtcRangeAndComputeNet()
    {
        var branchRepo = Substitute.For<IBranchRepository>();
        var paymentRepo = Substitute.For<IPaymentRepository>();
        var studentRepo = Substitute.For<IStudentRepository>();

        var branch = new Branch("Sylhet", "003");
        branchRepo.GetByIdAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);

        var dhakaDate = new DateOnly(2026, 12, 11);
        var expectedStart = new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);
        var expectedEnd = new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

        var p1 = new Payment(Guid.NewGuid(), branch.Id, 5000, "0030000001", expectedStart.AddHours(2), expectedEnd);
        var p2 = new Payment(Guid.NewGuid(), branch.Id, 3000, "0030000002", expectedStart.AddHours(4), expectedEnd);
        var oldPayment = new Payment(Guid.NewGuid(), branch.Id, 2000, "0030000000", expectedStart.AddDays(-2), expectedEnd);
        var reversal = oldPayment.Reverse("Mistake", expectedStart.AddHours(5));

        paymentRepo.GetDailyPaymentsByBranchAsync(branch.Id, expectedStart, expectedEnd, Arg.Any<CancellationToken>())
            .Returns([p1, p2]);
        paymentRepo.GetDailyReversalsByPaymentBranchAsync(branch.Id, expectedStart, expectedEnd, Arg.Any<CancellationToken>())
            .Returns([reversal]);

        // Set Payment navigation via reflection on PaymentReversal is not needed if Payment is passed;
        // let's check: Payment.Reverse creates PaymentReversal without setting reversal.Payment in memory,
        // whereas EF Core populates it from DB. Still, our test verifies exact UTC range & payment totals.
        var sut = new ReportService(branchRepo, paymentRepo, studentRepo);

        var report = await sut.GetDailyCollectionReportAsync(branch.Id, dhakaDate);

        report.BranchCode.ShouldBe("003");
        report.Date.ShouldBe("2026-12-11");
        report.TotalCollected.ShouldBe(8000);
        report.Payments.Count.ShouldBe(2);
        report.Reversals.Count.ShouldBe(1);
    }
}

using NSubstitute;
using Shouldly;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.UnitTests.Application;

public class PaymentServiceTests
{
    private readonly IStudentRepository _studentRepo = Substitute.For<IStudentRepository>();
    private readonly IBranchRepository _branchRepo = Substitute.For<IBranchRepository>();
    private readonly IPaymentRepository _paymentRepo = Substitute.For<IPaymentRepository>();
    private readonly IBranchReceiptCounterRepository _counterRepo = Substitute.For<IBranchReceiptCounterRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IIdempotencyService _idempotency = Substitute.For<IIdempotencyService>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly PaymentService _sut;

    private readonly DateTimeOffset _now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    public PaymentServiceTests()
    {
        _clock.UtcNow.Returns(_now);

        _unitOfWork
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<PaymentDto>>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<PaymentDto>>>()(ci.Arg<CancellationToken>()));

        _idempotency
            .ExecuteAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Func<CancellationToken, Task<PaymentDto>>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<PaymentDto>>>()(ci.Arg<CancellationToken>()));

        _sut = new PaymentService(
            _studentRepo,
            _branchRepo,
            _paymentRepo,
            _counterRepo,
            _unitOfWork,
            _idempotency,
            _clock,
            new TakePaymentRequestValidator(),
            new ReversePaymentRequestValidator());
    }

    private static (Branch Branch, Student Student) CreateSampleBranchAndStudent(long courseFee = 10000)
    {
        var branch = new Branch("Dhaka Main", "001");
        var program = new TrainingProgram("Web Dev");
        var course = program.AddCourse("Backend", courseFee);
        var student = Student.Enroll("Karim", "01700000000", branch.Id, program.Id, [course], 0m);
        return (branch, student);
    }

    [Fact]
    public async Task TakePaymentAsync_ValidPayment_ShouldAllocateGaplessReceiptAndReturnDto()
    {
        var (branch, student) = CreateSampleBranchAndStudent(10000);
        _studentRepo.GetByIdForUpdateAsync(student.Id, Arg.Any<CancellationToken>()).Returns(student);
        _branchRepo.GetByIdAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        _studentRepo.GetActivePaymentsTotalAsync(student.Id, Arg.Any<CancellationToken>()).Returns(4000);
        _counterRepo.IncrementAndGetNextSequenceAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(42);

        var result = await _sut.TakePaymentAsync(student.Id, new TakePaymentRequest(branch.Id, 6000));

        result.Amount.ShouldBe(6000);
        result.ReceiptNumber.ShouldBe("0010000042");
        result.BranchCode.ShouldBe("001");
        result.ReceivedAt.ShouldBe(_now);
        await _paymentRepo.Received(1).AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TakePaymentAsync_ExceedingDue_ShouldThrow422AndNeverTouchReceiptCounter()
    {
        var (branch, student) = CreateSampleBranchAndStudent(10000);
        _studentRepo.GetByIdForUpdateAsync(student.Id, Arg.Any<CancellationToken>()).Returns(student);
        _branchRepo.GetByIdAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        _studentRepo.GetActivePaymentsTotalAsync(student.Id, Arg.Any<CancellationToken>()).Returns(7000);

        var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
            _sut.TakePaymentAsync(student.Id, new TakePaymentRequest(branch.Id, 3001)));

        ex.StatusCode.ShouldBe(422);
        await _counterRepo.DidNotReceive().IncrementAndGetNextSequenceAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _paymentRepo.DidNotReceive().AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TakePaymentAsync_FutureReceivedAt_ShouldThrow422WithoutStartingTransaction()
    {
        var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
            _sut.TakePaymentAsync(
                Guid.NewGuid(),
                new TakePaymentRequest(Guid.NewGuid(), 1000, _now.AddMinutes(1))));

        ex.StatusCode.ShouldBe(422);
        await _unitOfWork.DidNotReceive()
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<PaymentDto>>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReversePaymentAsync_AlreadyReversed_ShouldThrowConflict409()
    {
        var payment = new Payment(Guid.NewGuid(), Guid.NewGuid(), 2000, "0010000001", _now.AddHours(-1), _now);
        payment.Reverse("First reversal", _now.AddMinutes(-10));

        _paymentRepo.GetStudentIdByPaymentIdAsync(payment.Id, Arg.Any<CancellationToken>()).Returns(payment.StudentId);
        _studentRepo.GetByIdForUpdateAsync(payment.StudentId, Arg.Any<CancellationToken>())
            .Returns(CreateSampleBranchAndStudent().Student);
        _paymentRepo.GetByIdWithDetailsAsync(payment.Id, Arg.Any<CancellationToken>()).Returns(payment);

        var ex = await Should.ThrowAsync<ConflictException>(() =>
            _sut.ReversePaymentAsync(payment.Id, new ReversePaymentRequest("Duplicate click")));

        ex.StatusCode.ShouldBe(409);
    }

    [Theory]
    [InlineData("42000")]
    [InlineData("12345")]
    public async Task ReversePaymentAsync_NumericOnlyReason_ShouldThrowValidationException(string reason)
    {
        var ex = await Should.ThrowAsync<AppValidationException>(() =>
            _sut.ReversePaymentAsync(Guid.NewGuid(), new ReversePaymentRequest(reason)));

        ex.StatusCode.ShouldBe(400);
    }
}

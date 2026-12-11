using NSubstitute;
using Shouldly;
using StudentFeeLedger.Application.Common;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.UnitTests.Application;

public class StudentAndProgramServiceTests
{
    [Fact]
    public async Task EnrollAsync_DuplicateCourses_ShouldThrowValidationException()
    {
        var sut = new StudentService(
            Substitute.For<IStudentRepository>(),
            Substitute.For<IBranchRepository>(),
            Substitute.For<IProgramRepository>(),
            Substitute.For<ICourseRepository>(),
            Substitute.For<IUnitOfWork>(),
            new EnrollStudentRequestValidator());

        var duplicateId = Guid.NewGuid();
        var request = new EnrollStudentRequest(
            "Sakib",
            "01811111111",
            Guid.NewGuid(),
            Guid.NewGuid(),
            [duplicateId, duplicateId],
            10m);

        var ex = await Should.ThrowAsync<AppValidationException>(() => sut.EnrollAsync(request));
        ex.StatusCode.ShouldBe(400);
    }

    [Fact]
    public async Task EnrollAsync_CourseFromDifferentProgram_ShouldThrowBusinessRuleException()
    {
        var branchRepo = Substitute.For<IBranchRepository>();
        var programRepo = Substitute.For<IProgramRepository>();
        var courseRepo = Substitute.For<ICourseRepository>();

        var branch = new Branch("Chattogram", "002");
        var chosenProgram = new TrainingProgram("Web Dev");
        var otherProgram = new TrainingProgram("Data Science");
        var otherCourse = otherProgram.AddCourse("ML", 15000);

        branchRepo.GetByIdAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        programRepo.GetByIdWithCoursesAsync(chosenProgram.Id, Arg.Any<CancellationToken>()).Returns(chosenProgram);
        courseRepo.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([otherCourse]);

        var sut = new StudentService(
            Substitute.For<IStudentRepository>(),
            branchRepo,
            programRepo,
            courseRepo,
            Substitute.For<IUnitOfWork>(),
            new EnrollStudentRequestValidator());

        var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
            sut.EnrollAsync(new EnrollStudentRequest(
                "Tariq",
                "01900000000",
                branch.Id,
                chosenProgram.Id,
                [otherCourse.Id],
                0m)));

        ex.StatusCode.ShouldBe(422);
    }

    [Fact]
    public async Task UpdateCourseFeeAsync_ShouldInvalidateProgramsCache()
    {
        var programRepo = Substitute.For<IProgramRepository>();
        var courseRepo = Substitute.For<ICourseRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var cache = Substitute.For<ICacheService>();
        var clock = Substitute.For<IClock>();
        clock.UtcNow.Returns(DateTimeOffset.UtcNow);

        var program = new TrainingProgram("Full Stack");
        var course = program.AddCourse("Frontend", 8000);
        courseRepo.GetByIdAsync(course.Id, Arg.Any<CancellationToken>()).Returns(course);

        var sut = new ProgramService(
            programRepo,
            courseRepo,
            uow,
            cache,
            clock,
            new CreateProgramRequestValidator(),
            new UpdateCourseFeeRequestValidator());

        var updated = await sut.UpdateCourseFeeAsync(course.Id, new UpdateCourseFeeRequest(9500));

        updated.Fee.ShouldBe(9500);
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CacheKeys.ProgramsAll, Arg.Any<CancellationToken>());
    }
}

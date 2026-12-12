using System.Net;
using System.Net.Http.Json;
using Shouldly;
using StudentFeeLedger.Application.DTOs.Branches;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.IntegrationTests.Infrastructure;

namespace StudentFeeLedger.IntegrationTests;

[Collection("Integration")]
public sealed class LedgerSearchAndEdgeCaseTests : IAsyncLifetime
{
    private readonly LedgerApiFactory _factory;
    private readonly HttpClient _client;

    public LedgerSearchAndEdgeCaseTests(LedgerApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _factory.Clock.UtcNow = new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
        await _factory.ResetDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SearchStudents_ByNameOrMobile_ShouldFilterCorrectlyAndReturnDue()
    {
        var branch = await (await _client.PostAsJsonAsync("/branches", new CreateBranchRequest("Rajshahi", "004")))
            .Content.ReadFromJsonAsync<BranchDto>();

        var program = await (await _client.PostAsJsonAsync("/programs", new CreateProgramRequest(
                "QA Engineering",
                null,
                [new CreateCourseItemRequest("Automation", 8000)])))
            .Content.ReadFromJsonAsync<ProgramDto>();

        var s1 = await (await _client.PostAsJsonAsync("/students", new EnrollStudentRequest(
                "Tanvir Hasan", "01755112233", branch!.Id, program!.Id, [program.Courses[0].Id], 10m)))
            .Content.ReadFromJsonAsync<StudentLedgerDto>();

        await _client.PostAsJsonAsync("/students", new EnrollStudentRequest(
            "Nadia Islam", "01899445566", branch.Id, program.Id, [program.Courses[0].Id], 0m));

        // 8000 - 800 = 7200 payable; pay 2200 -> 5000 due
        await _client.PostAsJsonAsync($"/students/{s1!.Id}/payments", new TakePaymentRequest(branch.Id, 2200));

        var byName = await _client.GetFromJsonAsync<List<StudentSummaryDto>>("/students?search=tanvir");
        byName!.Count.ShouldBe(1);
        byName[0].TotalPayable.ShouldBe(7200);
        byName[0].TotalPaid.ShouldBe(2200);
        byName[0].Due.ShouldBe(5000);

        var byMobile = await _client.GetFromJsonAsync<List<StudentSummaryDto>>("/students?search=01899");
        byMobile!.Count.ShouldBe(1);
        byMobile[0].Name.ShouldBe("Nadia Islam");
    }

    [Fact]
    public async Task ConcurrentDoubleReversal_ShouldAllowOnlyOneAndReturn409ForOthers()
    {
        var branch = await (await _client.PostAsJsonAsync("/branches", new CreateBranchRequest("Khulna", "005")))
            .Content.ReadFromJsonAsync<BranchDto>();

        var program = await (await _client.PostAsJsonAsync("/programs", new CreateProgramRequest(
                "UI/UX",
                null,
                [new CreateCourseItemRequest("Figma", 6000)])))
            .Content.ReadFromJsonAsync<ProgramDto>();

        var student = await (await _client.PostAsJsonAsync("/students", new EnrollStudentRequest(
                "Farhan", "01611223344", branch!.Id, program!.Id, [program.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentLedgerDto>();

        var payment = await (await _client.PostAsJsonAsync(
                $"/students/{student!.Id}/payments",
                new TakePaymentRequest(branch.Id, 6000)))
            .Content.ReadFromJsonAsync<PaymentDto>();

        var tasks = Enumerable.Range(0, 6)
            .Select(_ => _client.PostAsJsonAsync(
                $"/payments/{payment!.Id}/reversal",
                new ReversePaymentRequest("Double click stress test")))
            .ToArray();

        var responses = await Task.WhenAll(tasks);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(5);
    }

    [Fact]
    public async Task TakePayment_WithFutureReceivedAt_ShouldReturn422()
    {
        var branch = await (await _client.PostAsJsonAsync("/branches", new CreateBranchRequest("Barishal", "006")))
            .Content.ReadFromJsonAsync<BranchDto>();

        var program = await (await _client.PostAsJsonAsync("/programs", new CreateProgramRequest(
                "DevOps",
                null,
                [new CreateCourseItemRequest("Docker", 9000)])))
            .Content.ReadFromJsonAsync<ProgramDto>();

        var student = await (await _client.PostAsJsonAsync("/students", new EnrollStudentRequest(
                "Mehedi", "01511223344", branch!.Id, program!.Id, [program.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentLedgerDto>();

        var response = await _client.PostAsJsonAsync(
            $"/students/{student!.Id}/payments",
            new TakePaymentRequest(branch.Id, 1000, _factory.Clock.UtcNow.AddMinutes(5)));

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }
}

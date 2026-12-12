using System.Net;
using System.Net.Http.Json;
using Shouldly;
using StudentFeeLedger.Application.DTOs.Branches;
using StudentFeeLedger.Application.DTOs.Payments;
using StudentFeeLedger.Application.DTOs.Programs;
using StudentFeeLedger.Application.DTOs.Reports;
using StudentFeeLedger.Application.DTOs.Students;
using StudentFeeLedger.IntegrationTests.Infrastructure;

namespace StudentFeeLedger.IntegrationTests;

[Collection("Integration")]
public sealed class LedgerEndToEndAndConcurrencyTests : IAsyncLifetime
{
    private readonly LedgerApiFactory _factory;
    private readonly HttpClient _client;

    public LedgerEndToEndAndConcurrencyTests(LedgerApiFactory factory)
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
    public async Task FeeSnapshot_WhenCourseFeeUpdated_ShouldNotAffectPreviouslyEnrolledStudents()
    {
        var branch = await CreateBranchAsync("Dhaka Main", "001");
        var program = await CreateProgramAsync("Web Dev", ("Frontend", 10000), ("Backend", 12000));

        var oldStudent = await EnrollStudentAsync("Old Student", "01711111111", branch.Id, program.Id,
            program.Courses.Select(c => c.Id).ToArray(), 15m);

        // 22000 * 15% = 3300 discount -> 18700 payable
        oldStudent.TotalFee.ShouldBe(22000);
        oldStudent.TotalDiscount.ShouldBe(3300);
        oldStudent.TotalPayable.ShouldBe(18700);

        // Update Frontend fee from 10000 to 15000
        var frontend = program.Courses.Single(c => c.Name == "Frontend");
        var patchResponse = await _client.PatchAsJsonAsync($"/courses/{frontend.Id}", new UpdateCourseFeeRequest(15000));
        patchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Old student's ledger must remain completely unchanged
        var fetchedOld = await _client.GetFromJsonAsync<StudentLedgerDto>($"/students/{oldStudent.Id}");
        fetchedOld!.TotalFee.ShouldBe(22000);
        fetchedOld.TotalDiscount.ShouldBe(3300);
        fetchedOld.TotalPayable.ShouldBe(18700);
        fetchedOld.Due.ShouldBe(18700);

        // New student gets the updated fee
        var newStudent = await EnrollStudentAsync("New Student", "01722222222", branch.Id, program.Id,
            program.Courses.Select(c => c.Id).ToArray(), 0m);
        newStudent.TotalFee.ShouldBe(27000);
        newStudent.TotalPayable.ShouldBe(27000);
    }

    [Fact]
    public async Task ConcurrentPayments_OnSameStudent_ShouldNeverExceedPayableAndReturn422()
    {
        var branch = await CreateBranchAsync("Dhaka Main", "001");
        var program = await CreateProgramAsync("Backend Bootcamp", ("API", 5000));
        var student = await EnrollStudentAsync("Rahim", "01733333333", branch.Id, program.Id,
            [program.Courses[0].Id], 0m);

        // Fire 10 concurrent payments of 2000 Taka each against a 5000 Taka due.
        // Only 2 should succeed (total 4000, remaining due 1000), and 8 must fail with 422.
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => _client.PostAsJsonAsync(
                $"/students/{student.Id}/payments",
                new TakePaymentRequest(branch.Id, 2000)))
            .ToArray();

        var responses = await Task.WhenAll(tasks);

        var created = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        var rejected = responses.Where(r => r.StatusCode == HttpStatusCode.UnprocessableEntity).ToList();

        created.Count.ShouldBe(2);
        rejected.Count.ShouldBe(8);

        var ledger = await _client.GetFromJsonAsync<StudentLedgerDto>($"/students/{student.Id}");
        ledger!.TotalPaid.ShouldBe(4000);
        ledger.Due.ShouldBe(1000);
    }

    [Fact]
    public async Task ConcurrentPayments_MixedSuccessAnd422Failures_ShouldProduceGapless10DigitReceipts()
    {
        var branch = await CreateBranchAsync("Chattogram", "007");
        var program = await CreateProgramAsync("Full Stack", ("Core", 10000));
        var courseId = program.Courses[0].Id;

        // Enroll 5 students with 10,000 Taka due each
        var students = new List<StudentLedgerDto>();
        for (var i = 0; i < 5; i++)
        {
            students.Add(await EnrollStudentAsync($"Student {i}", $"0180000000{i}", branch.Id, program.Id, [courseId], 0m));
        }

        // Send 25 concurrent payments (5 per student of 3000 Taka each -> max 3 succeed per student = 15 successes, 10 fail with 422!)
        var paymentTasks = new List<Task<HttpResponseMessage>>();
        foreach (var student in students)
        {
            for (var j = 0; j < 5; j++)
            {
                paymentTasks.Add(_client.PostAsJsonAsync(
                    $"/students/{student.Id}/payments",
                    new TakePaymentRequest(branch.Id, 3000)));
            }
        }

        var responses = await Task.WhenAll(paymentTasks);
        var succeededPayments = new List<PaymentDto>();

        foreach (var response in responses)
        {
            if (response.StatusCode == HttpStatusCode.Created)
            {
                var dto = await response.Content.ReadFromJsonAsync<PaymentDto>();
                succeededPayments.Add(dto!);
            }
            else
            {
                response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            }
        }

        succeededPayments.Count.ShouldBe(15);

        // Verify all 15 receipts start with "007", are 10 digits, unique, and strictly contiguous 1..15 (ZERO gaps!)
        var sequences = succeededPayments
            .Select(p =>
            {
                p.ReceiptNumber.Length.ShouldBe(10);
                p.ReceiptNumber.ShouldStartWith("007");
                return long.Parse(p.ReceiptNumber[3..]);
            })
            .OrderBy(s => s)
            .ToList();

        sequences.ShouldBe(Enumerable.Range(1, 15).Select(x => (long)x).ToList());
    }

    [Fact]
    public async Task Reversal_ShouldReturn409OnSecondAttempt_NeverReuseReceipt_AndPreservePreviousDayReport()
    {
        var branchA = await CreateBranchAsync("Dhaka", "001");
        var branchB = await CreateBranchAsync("Sylhet", "002");
        var program = await CreateProgramAsync("Cloud", ("AWS", 10000));
        var student = await EnrollStudentAsync("Karim", "01911111111", branchA.Id, program.Id, [program.Courses[0].Id], 0m);

        // Day 1 in Asia/Dhaka: 2026-12-10 (2026-12-10 18:00:00Z is already 2026-12-11 00:00 +06:00)
        // Take payment at 2026-12-10 17:30:00Z -> 2026-12-10 23:30:00 +06:00 (Dhaka date = 2026-12-10)
        var day1PaymentTime = new DateTimeOffset(2026, 12, 10, 17, 30, 0, TimeSpan.Zero);
        _factory.Clock.UtcNow = day1PaymentTime;

        // Student enrolled at Branch A, pays at Branch B counter!
        var payResponse = await _client.PostAsJsonAsync(
            $"/students/{student.Id}/payments",
            new TakePaymentRequest(branchB.Id, 4000, day1PaymentTime));
        payResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payment1 = (await payResponse.Content.ReadFromJsonAsync<PaymentDto>())!;
        payment1.ReceiptNumber.ShouldBe("0020000001");

        // Advance to Day 2 in Asia/Dhaka: 2026-12-10 18:30:00Z -> 2026-12-11 00:30:00 +06:00
        _factory.Clock.UtcNow = new DateTimeOffset(2026, 12, 10, 18, 30, 0, TimeSpan.Zero);

        // Reverse payment1 on Day 2
        var revResponse = await _client.PostAsJsonAsync(
            $"/payments/{payment1.Id}/reversal",
            new ReversePaymentRequest("Wrong amount entered"));
        revResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Second reversal must return 409 Conflict
        var secondRev = await _client.PostAsJsonAsync(
            $"/payments/{payment1.Id}/reversal",
            new ReversePaymentRequest("Duplicate reversal"));
        secondRev.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Next payment at Branch B must get 0020000002 (never reuse 0020000001)
        var pay2Response = await _client.PostAsJsonAsync(
            $"/students/{student.Id}/payments",
            new TakePaymentRequest(branchB.Id, 3000));
        pay2Response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payment2 = (await pay2Response.Content.ReadFromJsonAsync<PaymentDto>())!;
        payment2.ReceiptNumber.ShouldBe("0020000002");

        // Day 1 report for Branch B must still show 4000 collected and 0 reversed!
        var day1Report = await _client.GetFromJsonAsync<DailyCollectionReportDto>(
            $"/branches/{branchB.Id}/collections?date=2026-12-10");
        day1Report!.TotalCollected.ShouldBe(4000);
        day1Report.TotalReversed.ShouldBe(0);
        day1Report.NetCollection.ShouldBe(4000);

        // Day 2 report for Branch B must show payment2 (+3000) and payment1 reversal (-4000) => net -1000
        var day2Report = await _client.GetFromJsonAsync<DailyCollectionReportDto>(
            $"/branches/{branchB.Id}/collections?date=2026-12-11");
        day2Report!.TotalCollected.ShouldBe(3000);
        day2Report.TotalReversed.ShouldBe(4000);
        day2Report.NetCollection.ShouldBe(-1000);

        // Bonus Due Report on Branch A (enrollment branch) shows 7000 due (10000 - 3000)
        var dueReport = await _client.GetFromJsonAsync<BranchDueReportDto>($"/branches/{branchA.Id}/due-report");
        dueReport!.TotalDue.ShouldBe(7000);
        dueReport.Programs.Single().TotalDue.ShouldBe(7000);
    }

    private async Task<BranchDto> CreateBranchAsync(string name, string code)
    {
        var response = await _client.PostAsJsonAsync("/branches", new CreateBranchRequest(name, code));
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<BranchDto>())!;
    }

    private async Task<ProgramDto> CreateProgramAsync(string name, params (string Name, long Fee)[] courses)
    {
        var req = new CreateProgramRequest(
            name,
            null,
            courses.Select(c => new CreateCourseItemRequest(c.Name, c.Fee)).ToList());
        var response = await _client.PostAsJsonAsync("/programs", req);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<ProgramDto>())!;
    }

    private async Task<StudentLedgerDto> EnrollStudentAsync(
        string name,
        string mobile,
        Guid branchId,
        Guid programId,
        Guid[] courseIds,
        decimal discountPercent)
    {
        var req = new EnrollStudentRequest(name, mobile, branchId, programId, courseIds, discountPercent);
        var response = await _client.PostAsJsonAsync("/students", req);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<StudentLedgerDto>())!;
    }
}

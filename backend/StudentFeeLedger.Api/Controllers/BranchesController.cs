using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.DTOs.Branches;
using StudentFeeLedger.Application.DTOs.Reports;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Domain.Common;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly IBranchService _branchService;
    private readonly IReportService _reportService;
    private readonly IClock _clock;

    public BranchesController(IBranchService branchService, IReportService reportService, IClock clock)
    {
        _branchService = branchService;
        _reportService = reportService;
        _clock = clock;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BranchDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BranchDto>> Create([FromBody] CreateBranchRequest request, CancellationToken ct)
    {
        var created = await _branchService.CreateAsync(request, ct);
        return Created($"/branches/{created.Id}", created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BranchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetAll(CancellationToken ct)
    {
        var branches = await _branchService.GetAllAsync(ct);
        return Ok(branches);
    }

    [HttpGet("{branchId:guid}/collections")]
    [ProducesResponseType(typeof(DailyCollectionReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DailyCollectionReportDto>> GetDailyCollections(
        Guid branchId,
        [FromQuery] string? date,
        CancellationToken ct)
    {
        DateOnly targetDate;
        if (string.IsNullOrWhiteSpace(date))
        {
            targetDate = BangladeshTime.ToDhakaDate(_clock.UtcNow);
        }
        else if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", out targetDate))
        {
            throw new AppValidationException("date", "Date must be in YYYY-MM-DD format.");
        }

        var report = await _reportService.GetDailyCollectionReportAsync(branchId, targetDate, ct);
        return Ok(report);
    }

    [HttpGet("{branchId:guid}/due-report")]
    [ProducesResponseType(typeof(BranchDueReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BranchDueReportDto>> GetDueReport(Guid branchId, CancellationToken ct)
    {
        var report = await _reportService.GetBranchDueReportAsync(branchId, ct);
        return Ok(report);
    }
}

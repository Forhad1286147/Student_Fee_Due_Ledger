using StudentFeeLedger.Application.DTOs.Reports;

namespace StudentFeeLedger.Application.Interfaces.Services;

public interface IReportService
{
    Task<DailyCollectionReportDto> GetDailyCollectionReportAsync(Guid branchId, DateOnly date, CancellationToken ct = default);
    Task<BranchDueReportDto> GetBranchDueReportAsync(Guid branchId, CancellationToken ct = default);
}

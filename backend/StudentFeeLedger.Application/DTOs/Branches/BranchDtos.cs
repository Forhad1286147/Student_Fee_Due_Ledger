namespace StudentFeeLedger.Application.DTOs.Branches;

public sealed record CreateBranchRequest(
    string Name,
    string? BranchCode = null,
    string? Address = null);

public sealed record BranchDto(
    Guid Id,
    string Name,
    string BranchCode,
    string? Address,
    DateTimeOffset CreatedAt);

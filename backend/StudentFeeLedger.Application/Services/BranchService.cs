using FluentValidation;
using StudentFeeLedger.Application.Common;
using StudentFeeLedger.Application.DTOs.Branches;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Application.Validators;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Application.Services;

public sealed class BranchService : IBranchService
{
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly IValidator<CreateBranchRequest> _validator;

    public BranchService(
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        IValidator<CreateBranchRequest> validator)
    {
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _validator = validator;
    }

    public async Task<BranchDto> CreateAsync(CreateBranchRequest request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAppAsync(request, ct);

        var branchCode = string.IsNullOrWhiteSpace(request.BranchCode)
            ? await _branchRepository.GetNextAvailableBranchCodeAsync(ct)
            : request.BranchCode.Trim();

        if (await _branchRepository.ExistsByCodeAsync(branchCode, ct))
        {
            throw new ConflictException($"Branch code '{branchCode}' already exists.");
        }

        var branch = new Branch(request.Name, branchCode, request.Address);

        await _branchRepository.AddAsync(branch, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(CacheKeys.BranchesAll, ct);

        return MapToDto(branch);
    }

    public async Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _cacheService.GetOrSetAsync(
            CacheKeys.BranchesAll,
            async token =>
            {
                var branches = await _branchRepository.GetAllAsync(token);
                return (IReadOnlyList<BranchDto>)branches.Select(MapToDto).ToList();
            },
            CacheKeys.CatalogTtl,
            ct);
    }

    private static BranchDto MapToDto(Branch b) =>
        new(b.Id, b.Name, b.BranchCode, b.Address, b.CreatedAt);
}

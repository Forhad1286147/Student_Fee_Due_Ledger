namespace StudentFeeLedger.Application.Common;

public static class CacheKeys
{
    public const string BranchesAll = "catalog:branches:all";
    public const string ProgramsAll = "catalog:programs:all";
    public static readonly TimeSpan CatalogTtl = TimeSpan.FromMinutes(10);
}

namespace StudentFeeLedger.Application.Interfaces.Infrastructure;

public interface IIdempotencyService
{
    Task<T> ExecuteAsync<T>(
        string scope,
        string? idempotencyKey,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}

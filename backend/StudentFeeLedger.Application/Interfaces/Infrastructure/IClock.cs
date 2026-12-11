namespace StudentFeeLedger.Application.Interfaces.Infrastructure;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

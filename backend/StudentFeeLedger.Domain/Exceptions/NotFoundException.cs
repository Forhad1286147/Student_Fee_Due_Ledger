namespace StudentFeeLedger.Domain.Exceptions;

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message)
        : base(message, 404, "NOT_FOUND")
    {
    }
}

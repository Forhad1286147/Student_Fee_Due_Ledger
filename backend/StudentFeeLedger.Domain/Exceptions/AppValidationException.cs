namespace StudentFeeLedger.Domain.Exceptions;

public sealed class AppValidationException : DomainException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public AppValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", 400, "VALIDATION_ERROR")
    {
        Errors = errors;
    }

    public AppValidationException(string field, string errorMessage)
        : this(new Dictionary<string, string[]> { [field] = [errorMessage] })
    {
    }
}

namespace TaskManager.Domain;

public sealed class InputValidationException(Dictionary<string, string> errors) : Exception("Invalid input.")
{
    public IReadOnlyDictionary<string, string> Errors { get; } = errors;
}

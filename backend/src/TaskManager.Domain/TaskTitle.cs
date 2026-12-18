namespace TaskManager.Domain;

public sealed record TaskTitle
{
    public const int MaxLength = 120;

    private TaskTitle(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static TaskTitle Create(string? value)
    {
        var title = value?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            throw new ArgumentException("A task title is required.", nameof(value));
        }

        if (title.Length > MaxLength)
        {
            throw new ArgumentException($"A task title must be {MaxLength} characters or fewer.", nameof(value));
        }

        return new TaskTitle(title);
    }
}

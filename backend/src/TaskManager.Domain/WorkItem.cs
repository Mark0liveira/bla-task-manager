using System.Globalization;

namespace TaskManager.Domain;

public enum WorkStatus
{
    Pending,
    InProgress,
    Completed
}

public sealed record WorkItem(
    Guid Id, Guid OwnerId, string Title, string Description, WorkStatus Status, DateOnly DueDate);

public sealed record WorkItemInput(string? Title, string? Description, string? Status, string? DueDate)
{
    public WorkItem Validate(Guid id, Guid ownerId, bool isNew)
    {
        var errors = new Dictionary<string, string>();
        string title = string.Empty;
        try
        {
            title = TaskTitle.Create(Title).Value;
        }
        catch (ArgumentException)
        {
            errors["title"] = $"Enter a title between 1 and {TaskTitle.MaxLength} characters.";
        }

        var description = Description?.Trim() ?? string.Empty;
        if (description.Length is 0 or > 2000)
        {
            errors["description"] = "Enter a description between 1 and 2,000 characters.";
        }

        var status = WorkStatus.Pending;
        if (!isNew && !TryReadStatus(Status, out status))
        {
            errors["status"] = "Choose Pending, InProgress or Completed.";
        }

        if (!DateOnly.TryParseExact(DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var dueDate))
        {
            errors["due_date"] = "Enter a calendar date in YYYY-MM-DD format.";
        }

        if (errors.Count > 0)
        {
            throw new InputValidationException(errors);
        }

        return new WorkItem(id, ownerId, title, description, status, dueDate);
    }

    private static bool TryReadStatus(string? value, out WorkStatus status)
    {
        return Enum.TryParse(value, out status) && status.ToString() == value && Enum.IsDefined(status);
    }
}

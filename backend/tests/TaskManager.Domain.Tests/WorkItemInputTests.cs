using TaskManager.Domain;

namespace TaskManager.Domain.Tests;

public sealed class WorkItemInputTests
{
    [Fact]
    public void Create_TrimsDescriptionAndAcceptsPastCalendarDate()
    {
        var owner = Guid.NewGuid();
        var input = new WorkItemInput(" Plan ", " Prepare the review ", "Completed", "2020-02-29");

        var task = input.Validate(Guid.NewGuid(), owner, isNew: true);

        Assert.Equal(owner, task.OwnerId);
        Assert.Equal("Plan", task.Title);
        Assert.Equal("Prepare the review", task.Description);
        Assert.Equal(new DateOnly(2020, 2, 29), task.DueDate);
        Assert.Equal(WorkStatus.Pending, task.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2026-02-29")]
    [InlineData("2026-12-18T10:00:00Z")]
    [InlineData("18/12/2026")]
    public void Update_ReportsInvalidFieldsTogether(string? dueDate)
    {
        var input = new WorkItemInput(" ", new string('d', 2001), "2", dueDate);

        var error = Assert.Throws<InputValidationException>(() =>
            input.Validate(Guid.NewGuid(), Guid.NewGuid(), isNew: false));

        Assert.Equal(new[] { "description", "due_date", "status", "title" }, error.Errors.Keys.Order());
    }

    [Theory]
    [InlineData("Pending", WorkStatus.Pending)]
    [InlineData("InProgress", WorkStatus.InProgress)]
    [InlineData("Completed", WorkStatus.Completed)]
    public void Update_AcceptsDefinedStatus(string status, WorkStatus expected)
    {
        var input = new WorkItemInput("Title", "Description", status, "9999-12-31");

        var task = input.Validate(Guid.NewGuid(), Guid.NewGuid(), isNew: false);

        Assert.Equal(expected, task.Status);
        Assert.Equal(DateOnly.MaxValue, task.DueDate);
    }
}

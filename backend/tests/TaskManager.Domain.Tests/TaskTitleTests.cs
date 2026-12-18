namespace TaskManager.Domain.Tests;

public sealed class TaskTitleTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n ")]
    public void Create_RejectsMissingOrWhitespaceTitle(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(() => TaskTitle.Create(value));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void Create_RejectsTitleLongerThan120Characters()
    {
        Assert.Throws<ArgumentException>(() => TaskTitle.Create(new string('t', 121)));
    }

    [Fact]
    public void Create_Accepts120CharactersAfterTrimming()
    {
        var value = new string('t', 120);
        Assert.Equal(value, TaskTitle.Create(" " + value + " ").Value);
    }

    [Fact]
    public void Create_TrimsSurroundingWhitespace()
    {
        var title = TaskTitle.Create("  Review the scaffold  ");

        Assert.Equal("Review the scaffold", title.Value);
    }
}

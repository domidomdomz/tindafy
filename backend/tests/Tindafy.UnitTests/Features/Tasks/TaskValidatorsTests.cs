using Tindafy.Api.Features.Tasks;

namespace Tindafy.UnitTests.Features.Tasks;

public class TaskValidatorsTests
{
    [Fact]
    public void Create_rejects_empty_title_and_default_customer()
    {
        var validator = new CreateFollowUpTaskValidator();
        var result = validator.Validate(new CreateFollowUpTaskRequest(
            CustomerId: Guid.Empty,
            Title: "  ",
            DueDate: DateOnly.FromDateTime(DateTime.UtcNow)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Title");
        Assert.Contains(result.Errors, e => e.PropertyName == "CustomerId");
    }

    [Fact]
    public void Create_rejects_oversized_title_and_notes()
    {
        var validator = new CreateFollowUpTaskValidator();
        var result = validator.Validate(new CreateFollowUpTaskRequest(
            CustomerId: Guid.NewGuid(),
            Title: new string('t', 201),
            DueDate: new DateOnly(2026, 12, 22),
            Notes: new string('n', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Title");
        Assert.Contains(result.Errors, e => e.PropertyName == "Notes");
    }

    [Fact]
    public void Create_accepts_valid_task()
    {
        var validator = new CreateFollowUpTaskValidator();
        var result = validator.Validate(new CreateFollowUpTaskRequest(
            CustomerId: Guid.NewGuid(),
            Title: TaskTitleSuggestions.CourtesyFollowUp,
            DueDate: new DateOnly(2026, 12, 22),
            Notes: "Call after restock"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_rejects_invalid_status()
    {
        var validator = new UpdateFollowUpTaskValidator();
        var result = validator.Validate(new UpdateFollowUpTaskRequest(
            Title: "Restock check",
            DueDate: new DateOnly(2026, 12, 22),
            Status: "Pending",
            Notes: null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Fact]
    public void Update_accepts_known_statuses()
    {
        var validator = new UpdateFollowUpTaskValidator();
        foreach (var status in TaskStatuses.All)
        {
            var result = validator.Validate(new UpdateFollowUpTaskRequest(
                Title: "Callback reminder",
                DueDate: new DateOnly(2026, 12, 22),
                Status: status));
            Assert.True(result.IsValid, status);
        }
    }
}

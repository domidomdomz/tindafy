namespace Tindafy.Api.Features.Tasks;

public sealed record FollowUpTaskResponse(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string Title,
    string? Notes,
    DateOnly DueDate,
    string Status,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt);

public sealed record CreateFollowUpTaskRequest(
    Guid CustomerId,
    string Title,
    DateOnly DueDate,
    string? Notes = null);

public sealed record UpdateFollowUpTaskRequest(
    string Title,
    DateOnly DueDate,
    string Status,
    string? Notes = null);

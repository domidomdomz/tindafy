namespace Tindafy.Api.Features.Audit;

public sealed record AuditEntryResponse(
    Guid Id,
    Guid ActorUserId,
    string Action,
    string EntityType,
    Guid EntityId,
    string? Details,
    DateTimeOffset CreatedAt);

public sealed record AuditListResponse(IReadOnlyList<AuditEntryResponse> Items);

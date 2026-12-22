namespace Tindafy.Api.Features.Demo;

public sealed record DemoSummaryResponse(
    string OrganizationName,
    int BranchCount,
    int ProductCount,
    int CustomerCount,
    int OpenTaskCount);

public sealed record DemoOutboxMessageResponse(
    Guid Id,
    string ToAddress,
    string Subject,
    string BodyHtml,
    string? BodyText,
    DateTimeOffset CreatedAt);

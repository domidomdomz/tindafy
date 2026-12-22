namespace Tindafy.Api.Features.Auth;

public sealed record RegisterOrgRequest(string OrganizationName, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record DemoLoginRequest(string Role);

public sealed record SelectBranchRequest(Guid BranchId);

public sealed record AuthSessionResponse(
    Guid UserId,
    Guid OrganizationId,
    string Email,
    string Role,
    bool IsDemo,
    Guid? BranchId);

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tindafy.Api.Common.Time;

namespace Tindafy.Api.Features.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";

    public string Audience { get; set; } = "";

    public string SigningKey { get; set; } = "";
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, IClock clock, IHostEnvironment environment)
{
    public const string AccessCookie = "tindafy_access";
    public const string RefreshCookie = "tindafy_refresh";

    public static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(7);

    public string CreateAccessToken(Guid userId, Guid organizationId, string role, bool isDemo, Guid? branchId)
    {
        var jwt = options.Value;
        var now = clock.UtcNow;
        var claims = new List<Claim>
        {
            new("org_id", organizationId.ToString()),
            new("uid", userId.ToString()),
            new("role", role),
            new("is_demo", isDemo ? "true" : "false"),
        };

        if (branchId is { } branch)
            claims.Add(new Claim("branch_id", branch.ToString()));

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.Add(AccessLifetime).UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (string Token, string TokenHash, DateTimeOffset ExpiresAt) CreateRefreshToken()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token), clock.UtcNow.Add(RefreshLifetime));
    }

    public string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public void AppendAccessCookie(HttpResponse response, string token) =>
        response.Cookies.Append(AccessCookie, token, BuildCookieOptions(clock.UtcNow.Add(AccessLifetime)));

    public void AppendRefreshCookie(HttpResponse response, string token, DateTimeOffset expiresAt) =>
        response.Cookies.Append(RefreshCookie, token, BuildCookieOptions(expiresAt));

    public void ClearAuthCookies(HttpResponse response)
    {
        var options = BuildCookieOptions(expires: null);
        response.Cookies.Delete(AccessCookie, options);
        response.Cookies.Delete(RefreshCookie, options);
    }

    private CookieOptions BuildCookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = environment.IsProduction(),
        Path = "/",
        IsEssential = true,
        Expires = expires,
    };
}

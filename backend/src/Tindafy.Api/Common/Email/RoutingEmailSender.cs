using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;

namespace Tindafy.Api.Common.Email;

/// <summary>
/// Routes demo-org mail to <see cref="DemoEmailMessage"/>; otherwise uses the configured driver.
/// </summary>
public sealed class RoutingEmailSender(
    AppDbContext db,
    ITenantContext tenant,
    IClock clock,
    IOptions<EmailOptions> options,
    ILogger<RoutingEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message.To);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Subject);

        if (await IsDemoContextAsync(cancellationToken))
        {
            var orgId = tenant.OrganizationId ?? DemoSeedConstants.OrganizationId;
            db.DemoEmailMessages.Add(new DemoEmailMessage
            {
                OrganizationId = orgId,
                ToAddress = message.To.Trim(),
                Subject = message.Subject.Trim(),
                BodyHtml = message.HtmlBody,
                BodyText = message.TextBody,
                CreatedAt = clock.UtcNow,
            });
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var opts = options.Value;
        switch (opts.Driver.Trim().ToLowerInvariant())
        {
            case "smtp":
                await SendSmtpAsync(opts, message, cancellationToken);
                break;
            case "resend":
                await SendResendAsync(opts, message, cancellationToken);
                break;
            default:
                logger.LogInformation(
                    "Console email to {To}: {Subject}",
                    message.To,
                    message.Subject);
                break;
        }
    }

    private async Task<bool> IsDemoContextAsync(CancellationToken ct)
    {
        if (tenant.IsDemo)
            return true;

        if (tenant.OrganizationId is { } orgId)
        {
            return await db.Organizations.AsNoTracking()
                .AnyAsync(o => o.Id == orgId && o.IsDemo, ct);
        }

        return false;
    }

    private static async Task SendSmtpAsync(EmailOptions opts, EmailMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(opts.SmtpHost))
            throw new InvalidOperationException("Email:SmtpHost is required when Email:Driver=smtp.");

        using var client = new System.Net.Mail.SmtpClient(opts.SmtpHost, opts.SmtpPort)
        {
            EnableSsl = opts.SmtpUseSsl,
        };
        if (!string.IsNullOrWhiteSpace(opts.SmtpUsername))
            client.Credentials = new System.Net.NetworkCredential(opts.SmtpUsername, opts.SmtpPassword);

        using var mail = new System.Net.Mail.MailMessage
        {
            From = new System.Net.Mail.MailAddress(opts.FromAddress, opts.FromName),
            Subject = message.Subject,
            Body = message.HtmlBody,
            IsBodyHtml = true,
        };
        mail.To.Add(message.To);
        if (!string.IsNullOrWhiteSpace(message.TextBody))
            mail.AlternateViews.Add(
                System.Net.Mail.AlternateView.CreateAlternateViewFromString(
                    message.TextBody,
                    null,
                    "text/plain"));

        await client.SendMailAsync(mail, ct);
    }

    private async Task SendResendAsync(EmailOptions opts, EmailMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(opts.ResendApiKey))
            throw new InvalidOperationException("Email:ResendApiKey is required when Email:Driver=resend.");

        using var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opts.ResendApiKey);

        var payload = new Dictionary<string, object?>
        {
            ["from"] = string.IsNullOrWhiteSpace(opts.FromName)
                ? opts.FromAddress
                : $"{opts.FromName} <{opts.FromAddress}>",
            ["to"] = new[] { message.To },
            ["subject"] = message.Subject,
            ["html"] = message.HtmlBody,
        };
        if (!string.IsNullOrWhiteSpace(message.TextBody))
            payload["text"] = message.TextBody;

        using var response = await http.PostAsJsonAsync("https://api.resend.com/emails", payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("Resend failed ({Status}): {Body}", (int)response.StatusCode, body);
            throw new InvalidOperationException($"Resend email failed with status {(int)response.StatusCode}.");
        }
    }
}

namespace Tindafy.Api.Common.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>smtp | resend | console</summary>
    public string Driver { get; set; } = "console";

    public string FromAddress { get; set; } = "noreply@tindafy.local";
    public string? FromName { get; set; } = "Tindafy";

    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 1025;
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }
    public bool SmtpUseSsl { get; set; }

    public string? ResendApiKey { get; set; }
}

public sealed class DemoOptions
{
    public const string SectionName = "Demo";

    /// <summary>Shared secret for cron-style <c>POST /api/demo/reset</c> via <c>X-Demo-Reset-Secret</c>.</summary>
    public string? ResetSecret { get; set; }

    /// <summary>When true (default outside Testing), seed the demo org on startup.</summary>
    public bool SeedOnStartup { get; set; } = true;
}

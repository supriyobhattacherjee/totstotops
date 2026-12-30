namespace TotsToTops.Infrastructure.Email;

using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TotsToTops.Application.Abstractions;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";
    public bool Enabled { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromEmail { get; set; } = "no-reply@totstotops.local";
    public string FromName { get; set; } = "TotsToTops Learning Portal";
    public string PortalLoginUrl { get; set; } = "http://localhost:4200/student/login";
}

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendStudentCredentialsAsync(
        string toEmail,
        string fullName,
        string username,
        string temporaryPassword,
        bool isPasswordReset = false,
        CancellationToken ct = default)
    {
        var subject = isPasswordReset
            ? "Your TotsToTops password has been reset"
            : "Welcome to TotsToTops! Your student login details";

        var body = $"""
            Hello {fullName},

            {(isPasswordReset
                ? "Your TotsToTops student portal password has been reset by an administrator."
                : "Your TotsToTops student portal account has been created by an administrator.")}

            Login URL: {_options.PortalLoginUrl}
            Username: {username}
            Temporary Password: {temporaryPassword}

            When you log in for the first time, you will be asked to:
            1. Set your own new password.
            2. Update your profile details (phone number, gender, etc.).

            Happy learning!
            TotsToTops Team
            """;

        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.Host))
        {
            _logger.LogInformation(
                "SMTP is not enabled. Student credentials generated for {Email} (username: {Username}). Share manually via the admin console.",
                toEmail, username);
            return new EmailSendResult(false, "Email not configured — share credentials manually.");
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.FromEmail, _options.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(toEmail, fullName));

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.UseSsl
            };
            if (!string.IsNullOrWhiteSpace(_options.Username))
            {
                client.Credentials = new NetworkCredential(_options.Username, _options.Password);
            }

            await client.SendMailAsync(message, ct);
            _logger.LogInformation("Sent student credentials email to {Email} (username: {Username}).", toEmail, username);
            return new EmailSendResult(true, "Sent via email.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send credentials email to {Email}.", toEmail);
            return new EmailSendResult(false, $"Email failed ({ex.Message}) — share credentials manually.");
        }
    }
}

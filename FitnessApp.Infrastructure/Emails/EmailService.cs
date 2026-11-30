using FitnessApp.Application.Features.Emails.Interfaces;
using FitnessApp.Application.Features.Settings.Interfaces;
using FitnessApp.Application.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net;

namespace FitnessApp.Infrastructure.Emails;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly AppSettings _appSettings;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<EmailSettings> emailSettings,
        IOptions<AppSettings> appSettings,
        ISettingsService settingsService,
        ILogger<EmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _appSettings = appSettings.Value;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var message = CreateMessage(
                toEmail,
                subject,
                AddApplicationLink(htmlBody),
                plainTextBody);

            using var smtpClient = new SmtpClient();

            await smtpClient.ConnectAsync(
                _emailSettings.SmtpHost,
                _emailSettings.SmtpPort,
                SecureSocketOptions.StartTls,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_emailSettings.SmtpUsername)
                && !string.IsNullOrWhiteSpace(_emailSettings.SmtpPassword))
            {
                await smtpClient.AuthenticateAsync(
                    _emailSettings.SmtpUsername,
                    _emailSettings.SmtpPassword,
                    cancellationToken);
            }

            await smtpClient.SendAsync(message, cancellationToken);
            await smtpClient.DisconnectAsync(quit: true, cancellationToken);

            _logger.LogInformation("Email sent successfully to {ToEmail} with subject {Subject}.", toEmail, subject);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Email send was cancelled for {ToEmail} with subject {Subject}.", toEmail, subject);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to send email to {ToEmail} with subject {Subject}.", toEmail, subject);
        }
    }

    public Task SendRegistrationPendingApprovalEmailAsync(
        string toEmail,
        string firstName,
        CancellationToken cancellationToken = default)
    {
        const string subject = "Nalog čeka verifikaciju";
        var plainTextBody = $"""
            Zdravo {firstName},

            Vaš nalog je uspešno kreiran i čeka verifikaciju od strane Sare. Kada vaš nalog bude odobren, dobićete email.

            FitnessApp je namenjen devojkama koje dolaze na Sarine treninge.

            Ako želite da se priključite grupi, javite se Sari na 064 266 0554 radi dogovora i svih potrebnih informacija.

            Sara - FitnessApp
            """;

        return SendAsync(
            toEmail,
            subject,
            BuildHtmlTemplate(
                "Nalog čeka verifikaciju",
                firstName,
                "Vaš nalog je uspešno kreiran i čeka verifikaciju od strane Sare. Kada vaš nalog bude odobren, dobićete email. FitnessApp je namenjen devojkama koje dolaze na Sarine treninge. Ako želite da se priključite grupi, javite se Sari na 064 266 0554 radi dogovora i svih potrebnih informacija."),
            plainTextBody,
            cancellationToken);
    }

    public async Task SendUserVerifiedEmailAsync(
        string toEmail,
        string firstName,
        CancellationToken cancellationToken = default)
    {
        const string subject = "Nalog je verifikovan";
        var cancellationDeadlineHours = await _settingsService.GetCancellationDeadlineHoursAsync(cancellationToken);
        var cancellationRuleText = cancellationDeadlineHours > 0
            ? $"najkasnije {cancellationDeadlineHours} h pre početka treninga"
            : "sve do početka treninga";
        var plainTextBody = $"""
            Zdravo {firstName},

            Vaš nalog je uspešno verifikovan. Sada možete koristiti FitnessApp sistem.

            Sara - FitnessApp
            """;

        plainTextBody += $"""

            Kako koristiti aplikaciju:
            - Rezervišite budući trening; možete imati najviše 3 naredne rezervacije.
            - Rezervacija je moguća i bez aktivnog paketa. Termin se skida tek kada prisustvujete treningu ili kada Sara označi izostanak.
            - Paket 6 i Paket 12 važe 30 dana od aktivacije. Pri obnovi Paketa 12 mogu se preneti najviše 2 neiskorišćena termina; termini iz Paketa 6 se ne prenose.
            - Pojedinačni termini ostaju aktivni dok ih ne iskoristite.
            - Rezervaciju možete otkazati {cancellationRuleText}.

            Stanje termina, sledeći trening i istoriju uplata možete proveriti u aplikaciji.
            """;

        await SendAsync(
            toEmail,
            subject,
            BuildHtmlTemplate(
                "Nalog je verifikovan",
                firstName,
                $"Vaš nalog je uspešno verifikovan. Rezervišite budući trening (najviše 3 naredne rezervacije). Paket 6 i Paket 12 važe 30 dana; uz obnovu Paketa 12 prenose se najviše 2 neiskorišćena termina, a pojedinačni termini važe dok ih ne iskoristite. Rezervaciju možete otkazati {cancellationRuleText}."),
            plainTextBody,
            cancellationToken);
    }

    public Task SendPasswordResetEmailAsync(
        string toEmail,
        string firstName,
        string resetUrl,
        CancellationToken cancellationToken = default)
    {
        const string subject = "Reset lozinke";
        var encodedFirstName = WebUtility.HtmlEncode(firstName);
        var encodedResetUrl = WebUtility.HtmlEncode(resetUrl);
        var plainTextBody = $"""
            Zdravo {firstName},

            Zatražen je reset lozinke za vaš nalog. Otvorite sledeći link da postavite novu lozinku:
            {resetUrl}

            Ako niste vi poslali zahtev, slobodno ignorišite ovu poruku.

            Sara - FitnessApp
            """;

        return SendAsync(
            toEmail,
            subject,
            $$"""
            <!doctype html>
            <html lang="sr">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>Reset lozinke</title>
            </head>
            <body style="margin:0;padding:0;background:#FFF8F3;font-family:Arial,sans-serif;color:#2F2933;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#FFF8F3;padding:24px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#FFFFFF;border-radius:8px;padding:28px;border:1px solid #F3E6DD;">
                      <tr>
                        <td>
                          <p style="margin:0 0 8px;color:#9B6EF3;font-size:14px;font-weight:bold;">Sara - FitnessApp</p>
                          <h1 style="margin:0 0 18px;font-size:24px;line-height:1.25;color:#2F2933;">Reset lozinke</h1>
                          <p style="margin:0 0 14px;font-size:16px;line-height:1.6;">Zdravo {{encodedFirstName}},</p>
                          <p style="margin:0 0 18px;font-size:16px;line-height:1.6;">
                            Zatražen je reset lozinke za vaš nalog. Kliknite na dugme ispod da postavite novu lozinku.
                          </p>
                          <p style="margin:0 0 18px;">
                            <a href="{{encodedResetUrl}}" style="display:inline-block;padding:12px 20px;background:#9B6EF3;color:#FFFFFF;text-decoration:none;border-radius:999px;font-weight:bold;">
                              Resetuj lozinku
                            </a>
                          </p>
                          <p style="margin:0;font-size:14px;line-height:1.6;color:#6B6470;">
                            Ako niste vi poslali zahtev, slobodno ignorišite ovu poruku.
                          </p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """,
            plainTextBody,
            cancellationToken);
    }

    public Task SendMembershipExpiringEmailAsync(
        string toEmail,
        string firstName,
        CancellationToken cancellationToken = default)
    {
        const string subject = "Članarina uskoro ističe";
        var plainTextBody = $"""
            Zdravo {firstName},

            Vaša članarina ističe za 3 dana. Javite se Sari ako želite da produžite članarinu.

            Sara - FitnessApp
            """;

        return SendAsync(
            toEmail,
            subject,
            BuildHtmlTemplate(
                "Članarina uskoro ističe",
                firstName,
                "Vaša članarina ističe za 3 dana. Javite se Sari ako želite da produžite članarinu."),
            plainTextBody,
            cancellationToken);
    }

    private MimeMessage CreateMessage(
        string toEmail,
        string subject,
        string htmlBody,
        string plainTextBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_emailSettings.FromName, _emailSettings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = plainTextBody
        }.ToMessageBody();

        return message;
    }

    private string AddApplicationLink(string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(_appSettings.FrontendUrl))
        {
            return htmlBody;
        }

        var frontendUrl = WebUtility.HtmlEncode(_appSettings.FrontendUrl.TrimEnd('/'));

        return htmlBody.Replace(
            "Sara - FitnessApp",
            $$"""<a href="{{frontendUrl}}" style="color:#9B6EF3;text-decoration:none;">Sara - FitnessApp</a>""",
            StringComparison.Ordinal);
    }

    private static string BuildHtmlTemplate(
        string title,
        string firstName,
        string message)
    {
        var encodedTitle = WebUtility.HtmlEncode(title);
        var encodedFirstName = WebUtility.HtmlEncode(firstName);
        var encodedMessage = WebUtility.HtmlEncode(message);

        return $$"""
            <!doctype html>
            <html lang="sr">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{{encodedTitle}}</title>
            </head>
            <body style="margin:0;padding:0;background:#FFF8F3;font-family:Arial,sans-serif;color:#2F2933;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#FFF8F3;padding:24px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#FFFFFF;border-radius:8px;padding:28px;border:1px solid #F3E6DD;">
                      <tr>
                        <td>
                          <p style="margin:0 0 8px;color:#9B6EF3;font-size:14px;font-weight:bold;">Sara - FitnessApp</p>
                          <h1 style="margin:0 0 18px;font-size:24px;line-height:1.25;color:#2F2933;">{{encodedTitle}}</h1>
                          <p style="margin:0 0 14px;font-size:16px;line-height:1.6;">Zdravo {{encodedFirstName}},</p>
                          <p style="margin:0;font-size:16px;line-height:1.6;">{{encodedMessage}}</p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }
}

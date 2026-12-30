using System.Net;
using System.Net.Mail;
using SuperMailServers.Mvc.Models;

namespace SuperMailServers.Mvc.Services;

/// <summary>
/// Optional SMTP notification sender for saved enquiries across all forms.
/// Sends to Smtp:ToEmail (defaults to sales@celexsa.com) when Smtp:Host is configured.
/// </summary>
public interface IMailNotificationService
{
    Task<bool> TrySendEnquiryNotificationAsync(MailServiceEnquiry enquiry, CancellationToken cancellationToken = default);
    Task<bool> TrySendManagementNotificationAsync(MailManagementEnquiry enquiry, CancellationToken cancellationToken = default);
    Task<bool> TrySendMigrationNotificationAsync(MailMigrationEnquiry enquiry, CancellationToken cancellationToken = default);
}

public class SmtpEmailNotificationService : IMailNotificationService
{
    private const string DefaultRecipientEmail = "sales@celexsa.com";

    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailNotificationService> _logger;

    public SmtpEmailNotificationService(IConfiguration configuration, ILogger<SmtpEmailNotificationService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task<bool> TrySendEnquiryNotificationAsync(MailServiceEnquiry enquiry, CancellationToken cancellationToken = default)
    {
        var body = $"""
            New Mail Server Enquiry ({enquiry.ReferenceCode})

            Customer: {enquiry.FullName} ({enquiry.CompanyName})
            Email: {enquiry.BusinessEmail}
            Phone: {enquiry.ContactNumber}
            Country: {enquiry.Country}

            Selected Solution: {enquiry.SelectedServiceName}
            Selected Package: {enquiry.SelectedPackageName}
            Verified Price Status: {enquiry.VerifiedPackagePrice}
            Server Nodes Requested: {enquiry.ServersRequired?.ToString() ?? "Not specified"}

            Requirements:
            {enquiry.AdditionalRequirements ?? "None"}
            """;

        return TrySendEmailAsync(
            $"[SuperMailServers] Enquiry {enquiry.ReferenceCode} - {enquiry.SelectedServiceName}",
            body,
            enquiry.ReferenceCode,
            enquiry.BusinessEmail,
            cancellationToken);
    }

    public Task<bool> TrySendManagementNotificationAsync(MailManagementEnquiry enquiry, CancellationToken cancellationToken = default)
    {
        var body = $"""
            New Mail Management Onboarding Request ({enquiry.ReferenceCode})

            Customer: {enquiry.FullName}
            Email: {enquiry.BusinessEmail}
            Phone: {enquiry.ContactNumber}

            Current Mail Provider: {enquiry.CurrentMailProvider}
            Support Level: {enquiry.SupportLevel}

            Mail Server & Deliverability Notes:
            {enquiry.WorkloadNotes ?? "None"}
            """;

        return TrySendEmailAsync(
            $"[SuperMailServers] Mail Management {enquiry.ReferenceCode} - {enquiry.SupportLevel}",
            body,
            enquiry.ReferenceCode,
            enquiry.BusinessEmail,
            cancellationToken);
    }

    public Task<bool> TrySendMigrationNotificationAsync(MailMigrationEnquiry enquiry, CancellationToken cancellationToken = default)
    {
        var body = $"""
            New Mail Migration Request ({enquiry.ReferenceCode})

            Customer: {enquiry.FullName} ({enquiry.CompanyName})
            Email: {enquiry.BusinessEmail}
            Phone: {enquiry.ContactNumber}
            Country: {enquiry.Country}

            Current ESP / SMTP Provider: {enquiry.CurrentSmtpProvider}
            Destination Mail Server Tier: {enquiry.DestinationMailService}
            Estimated Monthly Volume: {enquiry.MonthlyEmailVolume}
            Approximate List Size: {enquiry.ApproximateListSize ?? "Not specified"}
            Assets to Migrate: {enquiry.AssetsToMigrate}
            Preferred Schedule: {enquiry.PreferredSchedule ?? "Not specified"}

            Additional Requirements:
            {enquiry.AdditionalRequirements ?? "None"}
            """;

        return TrySendEmailAsync(
            $"[SuperMailServers] Mail Migration {enquiry.ReferenceCode} - {enquiry.DestinationMailService}",
            body,
            enquiry.ReferenceCode,
            enquiry.BusinessEmail,
            cancellationToken);
    }

    private async Task<bool> TrySendEmailAsync(
        string subject,
        string body,
        string referenceCode,
        string? replyToEmail,
        CancellationToken cancellationToken)
    {
        var host = _configuration["Smtp:Host"];
        var configuredToEmail = _configuration["Smtp:ToEmail"];
        var toEmail = string.IsNullOrWhiteSpace(configuredToEmail) ? DefaultRecipientEmail : configuredToEmail.Trim();

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation("SMTP not configured; enquiry {ReferenceCode} persisted locally (target recipient: {ToEmail}).", referenceCode, toEmail);
            return false;
        }

        try
        {
            var port = _configuration.GetValue<int?>("Smtp:Port") ?? 587;
            var enableSsl = _configuration.GetValue<bool?>("Smtp:EnableSsl") ?? true;
            var username = _configuration["Smtp:Username"];
            var password = _configuration["Smtp:Password"];
            var fromEmail = _configuration["Smtp:FromEmail"];
            if (string.IsNullOrWhiteSpace(fromEmail))
            {
                fromEmail = !string.IsNullOrWhiteSpace(username) ? username : toEmail;
            }

            using var client = new SmtpClient(host, port) { EnableSsl = enableSsl };
            if (!string.IsNullOrWhiteSpace(username))
            {
                client.Credentials = new NetworkCredential(username, password);
            }

            using var message = new MailMessage(fromEmail, toEmail)
            {
                Subject = subject,
                Body = body
            };

            if (!string.IsNullOrWhiteSpace(replyToEmail) && MailAddress.TryCreate(replyToEmail, out var replyAddress))
            {
                message.ReplyToList.Add(replyAddress);
            }

            await client.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SMTP notification failed for enquiry {ReferenceCode}; local record was preserved.", referenceCode);
            return false;
        }
    }
}

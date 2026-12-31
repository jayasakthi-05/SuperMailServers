using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Celexsa.Utilities.Integrations;
using SuperMailServers.Models;

namespace SuperMailServers.Services;

/// <summary>
/// Sends the company enquiry email and the customer thank-you email for every form.
/// Recipients come from EmailSettings; SMTP settings come from the "Smtp" section.
/// </summary>
public interface IMailNotificationService
{
    Task<bool> TrySendEnquiryNotificationAsync(MailServiceEnquiry enquiry, CancellationToken cancellationToken = default);
    Task<bool> TrySendManagementNotificationAsync(MailManagementEnquiry enquiry, CancellationToken cancellationToken = default);
    Task<bool> TrySendMigrationNotificationAsync(MailMigrationEnquiry enquiry, CancellationToken cancellationToken = default);
}

public class SmtpEmailNotificationService : IMailNotificationService
{
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SmtpEmailNotificationService> _logger;

    public SmtpEmailNotificationService(
        IEmailService emailService,
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<SmtpEmailNotificationService> logger)
    {
        _emailService = emailService;
        _config = config;
        _env = env;
        _logger = logger;
    }

    private sealed record Inquiry(
        string FormType,
        string ReferenceCode,
        string FullName,
        string Email,
        string Phone,
        string? Company,
        string? Message,
        string MarketingConsent,
        (string Label, string? Value)[] ExtraFields);

    // Contact / Mail Server enquiry form (home page, /MailServer and /contact)
    public Task<bool> TrySendEnquiryNotificationAsync(MailServiceEnquiry e, CancellationToken cancellationToken = default) =>
        SendAsync(new Inquiry(
            "Mail Server Enquiry", e.ReferenceCode, e.FullName, e.BusinessEmail, e.ContactNumber,
            e.CompanyName, e.AdditionalRequirements, e.ConsentAccepted ? "Yes" : "No",
            [
                ("Country", e.Country),
                ("Mail Solution", e.SelectedServiceName),
                ("Pricing Package", e.SelectedPackageName),
                ("Package Price", e.VerifiedPackagePrice),
                ("Server Nodes", e.ServersRequired?.ToString())
            ]));

    // /mail-management form
    public Task<bool> TrySendManagementNotificationAsync(MailManagementEnquiry e, CancellationToken cancellationToken = default) =>
        SendAsync(new Inquiry(
            "Mail Management Request", e.ReferenceCode, e.FullName, e.BusinessEmail, e.ContactNumber,
            null, e.WorkloadNotes, e.ConsentAccepted ? "Yes" : "No",
            [
                ("Current Mail Provider", e.CurrentMailProvider),
                ("Support Level", e.SupportLevel)
            ]));

    // /mail-migration form
    public Task<bool> TrySendMigrationNotificationAsync(MailMigrationEnquiry e, CancellationToken cancellationToken = default) =>
        SendAsync(new Inquiry(
            "Mail Migration Request", e.ReferenceCode, e.FullName, e.BusinessEmail, e.ContactNumber,
            e.CompanyName, e.AdditionalRequirements, e.ConsentAccepted ? "Yes" : "No",
            [
                ("Country", e.Country),
                ("Current ESP / SMTP Provider", e.CurrentSmtpProvider),
                ("Destination Tier", e.DestinationMailService),
                ("Monthly Email Volume", e.MonthlyEmailVolume),
                ("List Size", e.ApproximateListSize),
                ("Assets to Migrate", e.AssetsToMigrate),
                ("Preferred Schedule", e.PreferredSchedule)
            ]));

    /// Returns true only when the company email was really sent. The enquiry is already
    /// saved by the controller, so a mail or template problem is logged and never thrown.
    private async Task<bool> SendAsync(Inquiry inquiry)
    {
        try
        {
            var companyEmail = Setting("EmailSettings:CompanyEmail", AppConstants.DefaultCompanyEmail);
            var salesEmail = _config["EmailSettings:SalesEmail"];
            var nowText = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC";
            var values = BuildPlaceholders(inquiry, companyEmail);

            string Subject(string key, string fallback) => Setting(key, fallback)
                .Replace("{formLabel}", inquiry.FormType)
                .Replace("{FullName}", inquiry.FullName)
                .Replace("{ReferenceCode}", inquiry.ReferenceCode)
                .Replace("{now}", nowText);

            // 1. Company email
            var companyBody = Render(AppConstants.HTML_Email_Inquiry_Company, values)
                // Plain fallback so the lead is not lost if the template file is missing.
                ?? $"<p>New {values["FormType"]} ({values["ReferenceCode"]})</p>" +
                   $"<p>{values["FullName"]}<br />{values["Email"]}<br />{values["Phone"]}</p>" +
                   $"<table>{values["ExtraFieldsHtml"]}</table><p>{values["Message"]}</p>";

            var sent = await _emailService.SendAsync(
                inquiry.FullName,
                [companyEmail],
                Subject("EmailSettings:Subject_Company", AppConstants.DefaultEmailSubjectCompany),
                companyBody,
                bcc: string.IsNullOrWhiteSpace(salesEmail) ? null : [salesEmail],
                replyToList: [new MailAddress(inquiry.Email, inquiry.FullName)]);

            // 2. Thank-you email to the customer
            var thankYouBody = Render(AppConstants.HTML_Email_ThankYou_Customer, values);
            if (thankYouBody is not null)
            {
                await _emailService.SendAsync(
                    Setting("Smtp:FromName", "Super Mail Servers"),
                    [inquiry.Email],
                    Subject("EmailSettings:Subject_User", AppConstants.DefaultEmailSubjectUser),
                    thankYouBody,
                    replyToList: [new MailAddress(companyEmail, "SuperMailServers Support")]);
            }

            return sent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send emails for enquiry {ReferenceCode}; the local record was preserved.", inquiry.ReferenceCode);
            return false;
        }
    }

    private Dictionary<string, string> BuildPlaceholders(Inquiry inquiry, string companyEmail)
    {
        static string Html(string? value, string fallback = "Not provided") =>
            WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(value) ? fallback : value);

        var rows = new StringBuilder();
        foreach (var (label, value) in inquiry.ExtraFields)
        {
            if (string.IsNullOrWhiteSpace(value)) continue;
            rows.Append("<tr>")
                .Append("<td valign=\"top\" style=\"padding:10px 14px;font-size:13px;font-weight:600;color:#4B3A6E;background-color:#F6F3FE;border-bottom:1px solid #E4D7FC;\">")
                .Append(WebUtility.HtmlEncode(label))
                .Append("</td><td valign=\"top\" style=\"padding:10px 14px;font-size:13px;color:#1E0F3D;border-bottom:1px solid #E4D7FC;\">")
                .Append(WebUtility.HtmlEncode(value))
                .Append("</td></tr>");
        }

        return new Dictionary<string, string>
        {
            ["FormType"] = Html(inquiry.FormType),
            ["ReferenceCode"] = Html(inquiry.ReferenceCode),
            ["FullName"] = Html(inquiry.FullName),
            ["Email"] = Html(inquiry.Email),
            ["Phone"] = Html(inquiry.Phone),
            ["Company"] = Html(inquiry.Company == "Not Specified" ? null : inquiry.Company),
            ["Message"] = Html(inquiry.Message, "No additional message provided.")
                .Replace("&#13;", "").Replace("\r", "").Replace("&#10;", "<br />").Replace("\n", "<br />"),
            ["MarketingConsent"] = Html(inquiry.MarketingConsent),
            ["ExtraFieldsHtml"] = rows.ToString(),
            ["ReplySubject"] = Uri.EscapeDataString($"Re: {inquiry.FormType} {inquiry.ReferenceCode}"),
            ["SubmittedOn"] = DateTime.UtcNow.ToString("dd MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC",
            ["CompanyEmail"] = Html(companyEmail),
            ["SupportPhone"] = Html(AppConstants.SupportPhone),
            ["BaseUrl"] = Html(Setting("App:BaseUrl", AppConstants.DefaultBaseUrl))
        };
    }

    /// Fills {Placeholders} in one pass, so text typed by a visitor is never expanded again.
    private string? Render(string relativePath, IReadOnlyDictionary<string, string> values)
    {
        var path = Path.Combine(_env.ContentRootPath, relativePath);
        var template = File.Exists(path) ? CommonFuncs.ReadFileContent(path) : null;
        if (string.IsNullOrWhiteSpace(template))
        {
            _logger.LogWarning("Email template not found at {Path}.", path);
            return null;
        }

        return Regex.Replace(template, @"\{(\w+)\}", m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    }

    private string Setting(string key, string fallback) =>
        string.IsNullOrWhiteSpace(_config[key]) ? fallback : _config[key]!.Trim();
}

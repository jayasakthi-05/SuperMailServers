using SuperMailServers.Models;

namespace SuperMailServers.Services;

/// <summary>
/// Provides server-side SMTP and Email Campaign Server definitions, packages, and FAQs.
/// </summary>
public interface IMailCatalogService
{
    MailServiceOffering GetMailServerOffering();
    IReadOnlyList<MailServiceOffering> GetAllOfferings();
    MailServiceOffering? GetOfferingBySlug(string? slug);
    MailPackagePlan? GetPackageBySlug(string serviceSlug, string? packageSlug);
    IReadOnlyList<string> GetMailServerFaqCategories();
    IReadOnlyList<string> GetExistingSmtpProviderOptions();
}

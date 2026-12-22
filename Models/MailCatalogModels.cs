namespace SuperMailServers.Mvc.Models;

/// <summary>
/// Represents an icon + title + description card used across Mail Server page sections.
/// </summary>
public class ServiceContentCard
{
    public required string IconClass { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
}

/// <summary>
/// Represents a dedicated SMTP / Email Campaign Server offering, its structured sections, and packages.
/// </summary>
public class MailServiceOffering
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Tagline { get; init; }
    public required string ShortDescription { get; init; }
    public required string OverviewHeading { get; init; }
    public required string OverviewBody { get; init; }
    public required string BestSuitedFor { get; init; }
    public required string RouteUrl { get; init; }
    public required string IconClass { get; init; }
    public string LogoImagePath { get; init; } = "/images/logo-mark.svg";
    public string HeroImagePath { get; init; } = "/images/mail-server-hero.jpg";
    public required string InclusionNote { get; init; }
    public required IReadOnlyList<string> KeyFeatures { get; init; }
    public required IReadOnlyList<ServiceContentCard> Benefits { get; init; }
    public required IReadOnlyList<ServiceContentCard> TechSpecs { get; init; }
    public required IReadOnlyList<ServiceContentCard> Audiences { get; init; }
    public required IReadOnlyList<MailPackagePlan> Packages { get; init; }
    public required IReadOnlyList<FaqEntry> Faqs { get; init; }
}

/// <summary>
/// Represents a dedicated SMTP / Campaign Server package tier.
/// </summary>
public class MailPackagePlan
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Tagline { get; init; }
    public required string PriceDisplay { get; init; }
    public string? UsdPriceDisplay { get; init; }
    public required string BillingPeriod { get; init; }
    public required string ThroughputCapacity { get; init; }
    public required string StorageCapacity { get; init; }
    public required string SupportedDomains { get; init; }
    public required string SecuritySummary { get; init; }
    public required string BackupSummary { get; init; }
    public required string SupportLevel { get; init; }
    public required string PlanInclusionBadge { get; init; }
    public required string Limitations { get; init; }
    public bool IsHighlighted { get; init; }
    public string? HighlightBadge { get; init; }
    public string TargetAudience { get; init; } = string.Empty;
    public string MailsPerHour { get; init; } = string.Empty;
    public string MailsPerDay { get; init; } = string.Empty;
    public string IpAllocation { get; init; } = string.Empty;
    public string ServerType { get; init; } = string.Empty;
    public string IpWarmup { get; init; } = string.Empty;
    public string SetupTime { get; init; } = string.Empty;
    public required IReadOnlyList<string> IncludedFeatures { get; init; }
}

/// <summary>
/// Represents a categorized FAQ entry rendered with the pill-tab accordion pattern.
/// </summary>
public class FaqEntry
{
    public required string Id { get; init; }
    public required string Category { get; init; }
    public required string Question { get; init; }
    public required string Answer { get; init; }
}

/// <summary>
/// ViewModel for the shared FAQ partial following the category-pill + accordion structure.
/// </summary>
public class FaqSectionViewModel
{
    public string Eyebrow { get; init; } = "GOT QUESTIONS?";
    public string Heading { get; init; } = "Frequently Asked Questions";
    public string Subtitle { get; init; } = "Clear answers on SMTP/email campaign servers, dedicated IPs, warm-up, deliverability, pricing and compliance.";
    public string SearchPlaceholder { get; init; } = "Search mail server FAQs (e.g., SMTP, IP warm-up, DKIM, bounce, volume)...";
    public required IReadOnlyList<string> Categories { get; init; }
    public required IReadOnlyList<FaqEntry> Items { get; init; }
    public string AccordionId { get; init; } = "mailServerFaqAccordion";
}

/// <summary>
/// ViewModel for the dedicated /MailServer page.
/// </summary>
public class MailServerPageViewModel
{
    public required MailServiceOffering Service { get; init; }
    public required FaqSectionViewModel FaqSection { get; init; }
    public MailServiceEnquiryViewModel? EnquiryForm { get; init; }
}

using System.Security.Cryptography;
using Celexsa.Utilities.Integrations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperMailServers.Models;
using SuperMailServers.Services;

namespace SuperMailServers.Controllers;

public class MailMigrationController : Controller
{
    private static readonly IReadOnlyList<string> DestinationOptions =
    [
        "Basic",
        "Business",
        "Professional",
        "Enterprise",
        "Managed Mail Server Care",
        "Not Sure / Need Recommendation"
    ];

    private static readonly IReadOnlyList<string> ListSizes =
    [
        "Under 50,000 contacts",
        "50,000 – 250,000 contacts",
        "250,000 – 1,000,000 contacts",
        "1,000,000+ contacts",
        "Not Sure"
    ];

    private static readonly IReadOnlyList<string> MigrationDataTypes =
    [
        "Opt-in subscriber lists",
        "Suppression & bounce lists",
        "Email templates",
        "Campaign app / DB",
        "SMTP / webhook config"
    ];

    private static readonly IReadOnlyList<string> ScheduleChoices =
    [
        "As soon as possible",
        "Within 1 – 2 weeks",
        "Phased 30-day IP warm-up",
        "Planned future date / flexible"
    ];

    private readonly IMailCatalogService _catalog;
    private readonly IEnquiryStorageService _storage;
    private readonly IMailNotificationService _notifier;
    private readonly ILogger<MailMigrationController> _logger;

    public MailMigrationController(
        IMailCatalogService catalog,
        IEnquiryStorageService storage,
        IMailNotificationService notifier,
        ILogger<MailMigrationController> logger)
    {
        _catalog = catalog;
        _storage = storage;
        _notifier = notifier;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var vm = new MailMigrationViewModel();
        PopulateReferenceData(vm);

        if (TempData["MigrationSuccess"] as bool? == true)
        {
            vm.IsSubmittedSuccessfully = true;
            vm.ReferenceCode = TempData["MigrationRef"]?.ToString();
            vm.StatusMessage = TempData["MigrationMessage"]?.ToString();
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("InquiryLimit")]
    public async Task<IActionResult> Index(MailMigrationViewModel model, CancellationToken cancellationToken)
    {
        // Reject malformed or malicious input before anything is saved or emailed.
        ModelState.CheckContact(model.FullName, model.BusinessEmail, model.ContactNumber, model.CountryCode, model.PhoneNational);
        ModelState.CheckLine(nameof(model.CompanyName), model.CompanyName);
        ModelState.CheckLine(nameof(model.Country), model.Country);
        ModelState.CheckLine(nameof(model.MonthlyEmailVolume), model.MonthlyEmailVolume);
        ModelState.CheckOption(nameof(model.ApproximateListSize), model.ApproximateListSize, ListSizes);
        ModelState.CheckOption(nameof(model.PreferredSchedule), model.PreferredSchedule, ScheduleChoices);
        ModelState.CheckMessage(nameof(model.AdditionalRequirements), model.AdditionalRequirements);

        if (!_catalog.GetExistingSmtpProviderOptions().Contains(model.CurrentSmtpProvider))
        {
            ModelState.AddModelError(nameof(model.CurrentSmtpProvider), "Please select a valid current ESP or SMTP provider.");
        }

        if (!DestinationOptions.Contains(model.DestinationMailService))
        {
            ModelState.AddModelError(nameof(model.DestinationMailService), "Please select a valid destination Mail Server tier.");
        }

        if (!ModelState.IsValid)
        {
            PopulateReferenceData(model);
            return View(model);
        }

        var selectedTypes = model.SelectedDataTypes?
            .Where(t => MigrationDataTypes.Contains(t))
            .Distinct()
            .ToList() ?? [];

        var referenceCode = $"SMS-MIG-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var entity = new MailMigrationEnquiry
        {
            ReferenceCode = referenceCode,
            FullName = model.FullName.Trim(),
            CompanyName = string.IsNullOrWhiteSpace(model.CompanyName) ? "Not Specified" : model.CompanyName.Trim(),
            BusinessEmail = model.BusinessEmail.Trim(),
            ContactNumber = InputValidator.FormatFullPhoneNumber(model.CountryCode, model.ContactNumber),
            Country = string.IsNullOrWhiteSpace(model.Country) ? string.Empty : model.Country.Trim(),
            CurrentSmtpProvider = model.CurrentSmtpProvider.Trim(),
            DestinationMailService = model.DestinationMailService.Trim(),
            MonthlyEmailVolume = model.MonthlyEmailVolume.Trim(),
            ApproximateListSize = model.ApproximateListSize?.Trim(),
            AssetsToMigrate = selectedTypes.Count > 0 ? string.Join(", ", selectedTypes) : "Not specified",
            PreferredSchedule = model.PreferredSchedule?.Trim(),
            AdditionalRequirements = model.AdditionalRequirements?.Trim(),
            ConsentAccepted = model.ConsentAccepted,
            CreatedAtUtc = DateTime.UtcNow,
            ClientIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        try
        {
            await _storage.SaveMigrationEnquiryAsync(entity, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save MailMigrationEnquiry for {Email}", model.BusinessEmail);
            ModelState.AddModelError(string.Empty, "Unable to save your migration request right now. Please try again.");
            PopulateReferenceData(model);
            return View(model);
        }

        var emailSent = await _notifier.TrySendMigrationNotificationAsync(entity, cancellationToken);

        TempData["MigrationSuccess"] = true;
        TempData["MigrationRef"] = referenceCode;
        TempData["MigrationMessage"] = emailSent
            ? "Thank you for your enquiry. Your migration request has been sent to our deliverability team to plan your cutover and IP warm-up."
            : "Thank you for your enquiry. Our deliverability team will review your sending volume and migration details and contact you to plan your cutover and IP warm-up.";

        return Redirect($"{Url.Action(nameof(Index))}#migration-form");
    }

    private void PopulateReferenceData(MailMigrationViewModel vm)
    {
        vm.CurrentProviderOptions = _catalog.GetExistingSmtpProviderOptions();
        vm.DestinationServiceOptions = DestinationOptions;
        vm.ListSizeOptions = ListSizes;
        vm.DataTypeOptions = MigrationDataTypes;
        vm.ScheduleOptions = ScheduleChoices;
        vm.FaqSection = BuildMigrationFaqSection();
    }

    private static FaqSectionViewModel BuildMigrationFaqSection() => new()
    {
        Eyebrow = "GOT QUESTIONS?",
        Heading = "Mail Migration FAQs",
        Subtitle = "Answers about ESP cutover planning, 30-day IP warm-up, suppression lists, DNS alignment, and migration quotes.",
        SearchPlaceholder = "Search migration FAQs (e.g., warm-up, suppression, SendGrid, DNS, templates)...",
        AccordionId = "mailMigrationFaqAccordion",
        Categories = ["All FAQs", "Process & Warm-Up", "Lists & DNS", "Pricing & Support"],
        Items =
        [
            new FaqEntry { Id = "mmig-1", Category = "Process & Warm-Up", Question = "Will my email campaigns or transactional SMTP stop during migration?", Answer = "No sudden outage is required when planned cleanly. We provision and authenticate your new SuperMailServers node first, run staged warm-up traffic alongside your existing provider if needed, and coordinate DNS cutover only when you are ready." },
            new FaqEntry { Id = "mmig-2", Category = "Process & Warm-Up", Question = "How long does SMTP & campaign migration plus IP warm-up take?", Answer = "Server provisioning and list/template transfer typically take 1–3 business days depending on scope, followed by a structured 14 to 30-day IP warm-up schedule calibrated to your monthly sending volume." },
            new FaqEntry { Id = "mmig-3", Category = "Process & Warm-Up", Question = "Can you migrate from SaaS ESPs like SendGrid, Mailgun, Brevo, or Amazon SES?", Answer = "Yes. We regularly help teams transition off per-subscriber SaaS ESPs and cloud SMTP relays by exporting suppression lists, aligning sending subdomains, and matching SMTP/API webhook integrations." },
            new FaqEntry { Id = "mmig-4", Category = "Lists & DNS", Question = "Why is migrating global suppression and bounce lists critical?", Answer = "Sending to previously bounced, unsubscribed, or complaint-flagged addresses on a fresh dedicated IP can immediately hurt reputation. Importing your suppression list before warm-up protects your new IP pool from day one." },
            new FaqEntry { Id = "mmig-5", Category = "Lists & DNS", Question = "Can you transfer self-hosted MailWizz, Listmonk, or Mautic databases?", Answer = "Supported campaign databases, templates, lists, and SMTP relay profiles can be included in the agreed migration scope. Share your current software version so we can confirm the transfer approach." },
            new FaqEntry { Id = "mmig-6", Category = "Lists & DNS", Question = "Do I need to share my old ESP passwords?", Answer = "Public enquiry forms should never be used for passwords or API keys. Once your migration scope is confirmed, we explain the exact read/export steps or authorised access process securely." },
            new FaqEntry { Id = "mmig-7", Category = "Lists & DNS", Question = "Can transactional alerts and marketing blasts be separated during migration?", Answer = "Yes. We recommend separating transactional traffic (OTPs, invoices) and marketing campaigns onto distinct subdomains and isolated IP pools on Growth or Enterprise clusters." },
            new FaqEntry { Id = "mmig-8", Category = "Pricing & Support", Question = "What happens if bounce or DNS issues appear after cutover?", Answer = "Our team reviews delivery logs, bounce codes, PTR, SPF, DKIM, and DMARC alignment within the agreed post-migration support scope and guides next steps." },
            new FaqEntry { Id = "mmig-9", Category = "Pricing & Support", Question = "Do you provide a fixed migration quote?", Answer = "We provide a clear quote based on your submitted migration requirements and confirmed scope—factoring in current platform, monthly volume, campaign database size, and IP warm-up support." }
        ]
    };
}
using System.Security.Cryptography;
using Celexsa.Utilities.Integrations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperMailServers.Models;
using SuperMailServers.Services;

namespace SuperMailServers.Controllers;

public class MailManagementController : Controller
{
    private static readonly IReadOnlyList<string> ManagementProviders =
    [
        "SuperMailServers",
        "Self-Hosted Postfix / Exim / PowerMTA",
        "MailWizz / Listmonk / Mautic",
        "SendGrid",
        "Amazon SES",
        "Mailgun",
        "Brevo (Sendinblue)",
        "Other SMTP / Hosting Provider"
    ];

    private static readonly IReadOnlyList<string> SupportLevels =
    [
        "Essential",
        "Growth",
        "Complete"
    ];

    private readonly IEnquiryStorageService _storage;
    private readonly IMailNotificationService _notifier;
    private readonly ILogger<MailManagementController> _logger;

    public MailManagementController(
        IEnquiryStorageService storage,
        IMailNotificationService notifier,
        ILogger<MailManagementController> logger)
    {
        _storage = storage;
        _notifier = notifier;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index(string? level)
    {
        var vm = new MailManagementViewModel();
        if (!string.IsNullOrWhiteSpace(level) && SupportLevels.Contains(level, StringComparer.OrdinalIgnoreCase))
        {
            vm.SupportLevel = SupportLevels.First(l => string.Equals(l, level, StringComparison.OrdinalIgnoreCase));
        }

        PopulateReferenceData(vm);

        if (TempData["ManagementSuccess"] as bool? == true)
        {
            vm.IsSubmittedSuccessfully = true;
            vm.ReferenceCode = TempData["ManagementRef"]?.ToString();
            vm.StatusMessage = TempData["ManagementMessage"]?.ToString();
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("InquiryLimit")]
    public async Task<IActionResult> Index(MailManagementViewModel model, CancellationToken cancellationToken)
    {
        // Reject malformed or malicious input before anything is saved or emailed.
        ModelState.CheckContact(model.FullName, model.BusinessEmail, model.ContactNumber, model.CountryCode, model.PhoneNational);
        ModelState.CheckMessage(nameof(model.WorkloadNotes), model.WorkloadNotes);

        if (!ManagementProviders.Contains(model.CurrentMailProvider))
        {
            ModelState.AddModelError(nameof(model.CurrentMailProvider), "Please select a valid current mail provider.");
        }

        if (!SupportLevels.Contains(model.SupportLevel))
        {
            ModelState.AddModelError(nameof(model.SupportLevel), "Please select a valid support level.");
        }

        if (!ModelState.IsValid)
        {
            PopulateReferenceData(model);
            return View(model);
        }

        var referenceCode = $"SMS-MGT-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var entity = new MailManagementEnquiry
        {
            ReferenceCode = referenceCode,
            FullName = model.FullName.Trim(),
            BusinessEmail = model.BusinessEmail.Trim(),
            ContactNumber = InputValidator.FormatFullPhoneNumber(model.CountryCode, model.ContactNumber),
            CurrentMailProvider = model.CurrentMailProvider.Trim(),
            SupportLevel = model.SupportLevel.Trim(),
            WorkloadNotes = model.WorkloadNotes?.Trim(),
            ConsentAccepted = model.ConsentAccepted,
            CreatedAtUtc = DateTime.UtcNow,
            ClientIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        try
        {
            await _storage.SaveManagementEnquiryAsync(entity, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save MailManagementEnquiry for {Email}", model.BusinessEmail);
            ModelState.AddModelError(string.Empty, "Unable to save your onboarding request right now. Please try again.");
            PopulateReferenceData(model);
            return View(model);
        }

        var emailSent = await _notifier.TrySendManagementNotificationAsync(entity, cancellationToken);

        TempData["ManagementSuccess"] = true;
        TempData["ManagementRef"] = referenceCode;
        TempData["ManagementMessage"] = emailSent
            ? $"Thank you. Your Managed Mail Server ({entity.SupportLevel}) onboarding request has been sent to our SMTP engineering team."
            : $"Thank you. Your Managed Mail Server ({entity.SupportLevel}) onboarding request has been logged and an SMTP engineer will call you back shortly.";

        return Redirect($"{Url.Action(nameof(Index))}#management-form");
    }

    private static void PopulateReferenceData(MailManagementViewModel vm)
    {
        vm.ProviderOptions = ManagementProviders;
        vm.SupportLevelOptions = SupportLevels;
        vm.FaqSection = BuildFaqSection();
    }

    private static FaqSectionViewModel BuildFaqSection() => new()
    {
        Eyebrow = "GOT QUESTIONS?",
        Heading = "Mail Management FAQs",
        Subtitle = "Clear answers about ongoing SMTP administration, dedicated IP monitoring, DKIM rotation, MTA compatibility and scope.",
        SearchPlaceholder = "Search management FAQs (e.g., IP warm-up, RBL, DKIM, bounce, scope)...",
        AccordionId = "mailManagementFaqAccordion",
        Categories = ["All FAQs", "MTA & Deliverability", "Scope & Compatibility"],
        Items =
        [
            new FaqEntry { Id = "mm-1", Category = "MTA & Deliverability", Question = "What is dedicated Mail Server management?", Answer = "Mail Server management is the ongoing administration of your SMTP nodes, dedicated IPv4 pools, DNS authentication records (PTR, SPF, DKIM, DMARC), bounce/FBL pipelines, and campaign stack settings so your sending infrastructure stays healthy and organised." },
            new FaqEntry { Id = "mm-2", Category = "MTA & Deliverability", Question = "Can you manage sending domain onboarding and DKIM rotation?", Answer = "Yes. We can assist with adding new sending domains, generating and rotating 2048-bit RSA DKIM keys, aligning SPF and DMARC policies, and verifying SSL-secured tracking CNAMEs within your agreed service scope." },
            new FaqEntry { Id = "mm-3", Category = "MTA & Deliverability", Question = "Do you monitor IP reputation and blacklists (RBLs)?", Answer = "Yes. On Growth and Complete care scopes, we monitor dedicated IPv4 addresses against major RBL feeds, track bounce/complaint trends, and coordinate ISP throttling or remediation guidance if an IP flags." },
            new FaqEntry { Id = "mm-4", Category = "Scope & Compatibility", Question = "Which MTAs and campaign tools do you support?", Answer = "Supported tasks depend on your MTA and campaign stack (such as Postfix, Exim, PowerMTA, Postal, MailWizz, Listmonk, or Mautic) and administrator permissions. Share your current stack and we will confirm what we can manage." },
            new FaqEntry { Id = "mm-5", Category = "Scope & Compatibility", Question = "Is Mail Management the same as Mail Migration?", Answer = "No. Mail Management covers ongoing administration and deliverability care of your mail server environment. Mail Migration covers moving your opt-in lists, suppression records, templates, domains, and SMTP workflows from an existing ESP or server onto SuperMailServers." },
            new FaqEntry { Id = "mm-6", Category = "Scope & Compatibility", Question = "Do I need to move servers to use Mail Management?", Answer = "Not necessarily. We can review your existing dedicated SMTP node or SuperMailServers cluster and confirm which management tasks can be supported on your current platform." },
            new FaqEntry { Id = "mm-7", Category = "MTA & Deliverability", Question = "Can you guarantee 100% inbox placement with Managed Care?", Answer = "No provider can guarantee inbox placement, because recipient ISPs evaluate opt-in consent, complaint rates, and engagement. Managed Care keeps your PTR, SPF, DKIM, DMARC, throttling, and bounce hygiene technically clean to support strong deliverability." }
        ]
    };
}
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using SuperMailServers.Mvc.Models;
using SuperMailServers.Mvc.Services;

namespace SuperMailServers.Mvc.Controllers;

public class MailServiceEnquiryController : Controller
{
    private readonly IMailCatalogService _catalog;
    private readonly IEnquiryStorageService _storage;
    private readonly IMailNotificationService _notifier;
    private readonly ILogger<MailServiceEnquiryController> _logger;

    public MailServiceEnquiryController(
        IMailCatalogService catalog,
        IEnquiryStorageService storage,
        IMailNotificationService notifier,
        ILogger<MailServiceEnquiryController> logger)
    {
        _catalog = catalog;
        _storage = storage;
        _notifier = notifier;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index(string? service, string? package, int? servers)
    {
        var vm = BuildViewModel(service, package, servers);

        if (TempData["EnquirySuccess"] as bool? == true)
        {
            vm.IsSubmittedSuccessfully = true;
            vm.ReferenceCode = TempData["EnquiryRef"]?.ToString();
            vm.StatusMessage = TempData["EnquiryMessage"]?.ToString();
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(MailServiceEnquiryViewModel model, CancellationToken cancellationToken)
    {
        // Always resolve trusted service & package strictly server-side; never trust client-submitted price.
        var trustedService = _catalog.GetOfferingBySlug(model.SelectedServiceSlug);
        if (trustedService is null)
        {
            ModelState.AddModelError(nameof(model.SelectedServiceSlug), "The selected mail server solution is not valid.");
        }

        var trustedPackage = trustedService is not null
            ? (string.IsNullOrWhiteSpace(model.SelectedPackageSlug)
                ? trustedService.Packages.First()
                : _catalog.GetPackageBySlug(trustedService.Slug, model.SelectedPackageSlug))
            : null;

        if (trustedService is not null && !string.IsNullOrWhiteSpace(model.SelectedPackageSlug) && trustedPackage is null)
        {
            ModelState.AddModelError(nameof(model.SelectedPackageSlug), "The selected pricing package is invalid or does not belong to the chosen solution.");
        }

        if (!ModelState.IsValid || trustedService is null || trustedPackage is null)
        {
            PopulateReferenceData(model, trustedService, trustedPackage);
            return View(model);
        }

        var referenceCode = GenerateReferenceCode();
        var entity = new MailServiceEnquiry
        {
            ReferenceCode = referenceCode,
            FullName = model.FullName.Trim(),
            CompanyName = string.IsNullOrWhiteSpace(model.CompanyName) ? "Not Specified" : model.CompanyName.Trim(),
            BusinessEmail = model.BusinessEmail.Trim(),
            ContactNumber = model.ContactNumber.Trim(),
            Country = string.IsNullOrWhiteSpace(model.Country) ? "India" : model.Country.Trim(),
            SelectedServiceSlug = trustedService.Slug,
            SelectedServiceName = trustedService.Name,
            SelectedPackageSlug = trustedPackage.Slug,
            SelectedPackageName = trustedPackage.Name,
            VerifiedPackagePrice = trustedPackage.PriceDisplay,
            ServersRequired = model.ServersRequired,
            AdditionalRequirements = model.AdditionalRequirements?.Trim(),
            ConsentAccepted = model.ConsentAccepted,
            CreatedAtUtc = DateTime.UtcNow,
            ClientIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        try
        {
            await _storage.SaveServiceEnquiryAsync(entity, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist MailServiceEnquiry for {Email}", model.BusinessEmail);
            ModelState.AddModelError(string.Empty, "We could not save your enquiry right now. Please try again.");
            PopulateReferenceData(model, trustedService, trustedPackage);
            return View(model);
        }

        var emailSent = await _notifier.TrySendEnquiryNotificationAsync(entity, cancellationToken);

        TempData["EnquirySuccess"] = true;
        TempData["EnquiryRef"] = referenceCode;
        TempData["EnquiryMessage"] = emailSent
            ? $"Your enquiry for {trustedService.Name} ({trustedPackage.Name}) has been saved and forwarded to our SMTP engineering team."
            : $"Your enquiry for {trustedService.Name} ({trustedPackage.Name}) has been securely recorded. Our SMTP engineering team will review your reference and contact you shortly.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect($"{model.ReturnUrl}#contact-enquiry");
        }

        return RedirectToAction(nameof(Index), null, new { service = trustedService.Slug, package = trustedPackage.Slug }, "contact-form");
    }

    internal static MailServiceEnquiryViewModel BuildEmbeddedViewModel(
        IMailCatalogService catalog,
        string serviceSlug,
        bool? isSubmitted,
        string? referenceCode,
        string? statusMessage,
        string returnUrl)
    {
        var selectedService = catalog.GetOfferingBySlug(serviceSlug) ?? catalog.GetMailServerOffering();
        var defaultPackage = selectedService.Packages.FirstOrDefault(p => p.IsHighlighted)
            ?? selectedService.Packages.First();

        return new MailServiceEnquiryViewModel
        {
            SelectedServiceSlug = selectedService.Slug,
            SelectedPackageSlug = defaultPackage.Slug,
            ServersRequired = 1,
            ReturnUrl = returnUrl,
            HasPreselectedSolution = true,
            AvailableServices = [selectedService],
            ResolvedServiceName = selectedService.Name,
            ResolvedPackageName = defaultPackage.Name,
            ResolvedPackagePrice = defaultPackage.PriceDisplay,
            ResolvedPackageUsdPrice = defaultPackage.UsdPriceDisplay ?? defaultPackage.PriceDisplay,
            ResolvedBillingPeriod = defaultPackage.BillingPeriod,
            ResolvedInclusionBadge = defaultPackage.PlanInclusionBadge,
            IsSubmittedSuccessfully = isSubmitted == true,
            ReferenceCode = referenceCode,
            StatusMessage = statusMessage
        };
    }

    private MailServiceEnquiryViewModel BuildViewModel(string? serviceSlug, string? packageSlug, int? servers = null)
    {
        var selectedService = _catalog.GetOfferingBySlug(serviceSlug) ?? _catalog.GetMailServerOffering();
        var selectedPackage = _catalog.GetPackageBySlug(selectedService.Slug, packageSlug)
            ?? selectedService.Packages.First();

        var vm = new MailServiceEnquiryViewModel
        {
            SelectedServiceSlug = selectedService.Slug,
            SelectedPackageSlug = selectedPackage.Slug,
            ServersRequired = servers is >= 1 and <= 100 ? servers : 1,
            HasPreselectedSolution = !string.IsNullOrWhiteSpace(serviceSlug) || !string.IsNullOrWhiteSpace(packageSlug)
        };

        PopulateReferenceData(vm, selectedService, selectedPackage);
        return vm;
    }

    private void PopulateReferenceData(
        MailServiceEnquiryViewModel vm,
        MailServiceOffering? trustedService,
        MailPackagePlan? trustedPackage)
    {
        var fallbackService = trustedService ?? _catalog.GetMailServerOffering();
        var fallbackPackage = trustedPackage ?? fallbackService.Packages.First();

        vm.AvailableServices = _catalog.GetAllOfferings();
        vm.ResolvedServiceName = fallbackService.Name;
        vm.ResolvedPackageName = fallbackPackage.Name;
        vm.ResolvedPackagePrice = fallbackPackage.PriceDisplay;
        vm.ResolvedPackageUsdPrice = fallbackPackage.UsdPriceDisplay ?? fallbackPackage.PriceDisplay;
        vm.ResolvedBillingPeriod = fallbackPackage.BillingPeriod;
        vm.ResolvedInclusionBadge = fallbackPackage.PlanInclusionBadge;
    }

    private static string GenerateReferenceCode()
    {
        var randomDigits = RandomNumberGenerator.GetInt32(1000, 9999);
        return $"SMS-{DateTime.UtcNow:yyyyMMdd}-{randomDigits}";
    }
}

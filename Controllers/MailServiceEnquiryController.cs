using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Celexsa.Utilities.Integrations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperMailServers.Models;
using SuperMailServers.Services;

namespace SuperMailServers.Controllers;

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
    public IActionResult Index(string? service, string? package, int? servers, string? billing)
    {
        var vm = BuildViewModel(service, package, servers, billing);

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
    [EnableRateLimiting("InquiryLimit")]
    public async Task<IActionResult> Index(MailServiceEnquiryViewModel model, CancellationToken cancellationToken)
    {
        // Reject malformed or malicious input before anything is saved or emailed.
        ModelState.CheckContact(model.FullName, model.BusinessEmail, model.ContactNumber, model.CountryCode, model.PhoneNational);
        ModelState.CheckLine(nameof(model.CompanyName), model.CompanyName);
        ModelState.CheckLine(nameof(model.Country), model.Country);
        ModelState.CheckMessage(nameof(model.AdditionalRequirements), model.AdditionalRequirements);

        // Always resolve trusted service & package strictly server-side; never trust client-submitted price.
        var trustedService = _catalog.GetOfferingBySlug(model.SelectedServiceSlug);
        if (trustedService is null)
        {
            ModelState.AddModelError(nameof(model.SelectedServiceSlug), "The selected mail server solution is not valid.");
        }

        // Support composite "slug|cycle" dropdown values emitted when both monthly & yearly groups are shown.
        var rawPkgValue = model.SelectedPackageSlug;
        var parsedPkgSlug = rawPkgValue;
        var parsedBillingCycle = model.BillingCycle;
        if (!string.IsNullOrWhiteSpace(rawPkgValue) && rawPkgValue.Contains('|'))
        {
            var parts = rawPkgValue.Split('|', 2, StringSplitOptions.TrimEntries);
            parsedPkgSlug = parts[0];
            if (string.Equals(parts[1], "monthly", StringComparison.OrdinalIgnoreCase)
                || string.Equals(parts[1], "yearly", StringComparison.OrdinalIgnoreCase))
            {
                parsedBillingCycle = parts[1].ToLowerInvariant();
            }
        }
        model.SelectedPackageSlug = parsedPkgSlug;
        model.BillingCycle = parsedBillingCycle;

        var trustedPackage = trustedService is not null
            ? (string.IsNullOrWhiteSpace(parsedPkgSlug)
                ? trustedService.Packages.First()
                : _catalog.GetPackageBySlug(trustedService.Slug, parsedPkgSlug))
            : null;

        if (trustedService is not null && !string.IsNullOrWhiteSpace(parsedPkgSlug) && trustedPackage is null)
        {
            ModelState.AddModelError(nameof(model.SelectedPackageSlug), "The selected pricing package is invalid or does not belong to the chosen solution.");
        }

        if (!ModelState.IsValid || trustedService is null || trustedPackage is null)
        {
            PopulateReferenceData(model, trustedService, trustedPackage);
            return View(model);
        }

        var normalizedBilling = NormalizeBillingCycle(parsedBillingCycle);
        if (normalizedBilling == "both")
        {
            normalizedBilling = "monthly";
        }
        model.BillingCycle = normalizedBilling;
        var resolvedPricing = ResolvePackagePricing(trustedPackage, normalizedBilling);

        var referenceCode = GenerateReferenceCode();
        var entity = new MailServiceEnquiry
        {
            ReferenceCode = referenceCode,
            FullName = model.FullName.Trim(),
            CompanyName = string.IsNullOrWhiteSpace(model.CompanyName) ? "Not Specified" : model.CompanyName.Trim(),
            BusinessEmail = model.BusinessEmail.Trim(),
            ContactNumber = InputValidator.FormatFullPhoneNumber(model.CountryCode, model.ContactNumber),
            Country = string.IsNullOrWhiteSpace(model.Country) ? string.Empty : model.Country.Trim(),
            SelectedServiceSlug = trustedService.Slug,
            SelectedServiceName = trustedService.Name,
            SelectedPackageSlug = trustedPackage.Slug,
            SelectedPackageName = trustedPackage.Name,
            VerifiedPackagePrice = resolvedPricing.VerifiedPriceInr,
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

        return RedirectToAction(nameof(Index), null, new { service = trustedService.Slug, package = trustedPackage.Slug, billing = normalizedBilling }, "contact-form");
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
        var defaultPackage = selectedService.Packages.First();
        var defaultBilling = "both";
        var pricing = ResolvePackagePricing(defaultPackage, "monthly");

        return new MailServiceEnquiryViewModel
        {
            SelectedServiceSlug = selectedService.Slug,
            SelectedPackageSlug = defaultPackage.Slug,
            ServersRequired = 1,
            BillingCycle = defaultBilling,
            ReturnUrl = returnUrl,
            HasPreselectedSolution = false,
            AvailableServices = [selectedService],
            ResolvedServiceName = selectedService.Name,
            ResolvedPackageName = defaultPackage.Name,
            ResolvedPackagePrice = pricing.PriceInr,
            ResolvedPackageUsdPrice = pricing.PriceUsd,
            ResolvedBillingPeriod = pricing.PeriodInr,
            ResolvedInclusionBadge = defaultPackage.PlanInclusionBadge,
            IsSubmittedSuccessfully = isSubmitted == true,
            ReferenceCode = referenceCode,
            StatusMessage = statusMessage
        };
    }

    private MailServiceEnquiryViewModel BuildViewModel(string? serviceSlug, string? packageSlug, int? servers = null, string? billing = null)
    {
        var selectedService = _catalog.GetOfferingBySlug(serviceSlug) ?? _catalog.GetMailServerOffering();
        var selectedPackage = _catalog.GetPackageBySlug(selectedService.Slug, packageSlug)
            ?? selectedService.Packages.First();

        var vm = new MailServiceEnquiryViewModel
        {
            SelectedServiceSlug = selectedService.Slug,
            SelectedPackageSlug = selectedPackage.Slug,
            ServersRequired = servers is >= 1 and <= 100 ? servers : 1,
            BillingCycle = NormalizeBillingCycle(billing),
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
        vm.BillingCycle = NormalizeBillingCycle(vm.BillingCycle);
        var displayCycle = vm.BillingCycle == "both" ? "monthly" : vm.BillingCycle;
        var pricing = ResolvePackagePricing(fallbackPackage, displayCycle);

        vm.AvailableServices = _catalog.GetAllOfferings();
        vm.ResolvedServiceName = fallbackService.Name;
        vm.ResolvedPackageName = fallbackPackage.Name;
        vm.ResolvedPackagePrice = pricing.PriceInr;
        vm.ResolvedPackageUsdPrice = pricing.PriceUsd;
        vm.ResolvedBillingPeriod = pricing.PeriodInr;
        vm.ResolvedInclusionBadge = fallbackPackage.PlanInclusionBadge;
    }

    internal static string NormalizeBillingCycle(string? raw)
    {
        var value = raw?.Trim();
        if (string.Equals(value, "monthly", StringComparison.OrdinalIgnoreCase)) return "monthly";
        if (string.Equals(value, "yearly", StringComparison.OrdinalIgnoreCase)) return "yearly";
        return "both";
    }

    internal static decimal ParseMonthlyRate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)
            || raw.Contains("Custom", StringComparison.OrdinalIgnoreCase)
            || raw.Contains("Scoped", StringComparison.OrdinalIgnoreCase))
        {
            return 0m;
        }

        var m = Regex.Match(raw.Replace(",", ""), @"\d+(?:\.\d+)?");
        return m.Success && decimal.TryParse(m.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var val)
            ? val
            : 0m;
    }

    internal static bool IsQuoteOnlyPrice(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
        || raw.Contains("Custom", StringComparison.OrdinalIgnoreCase)
        || raw.Contains("Scoped", StringComparison.OrdinalIgnoreCase);

    internal static (string PriceInr, string PriceUsd, string PeriodInr, string OptionInr, string VerifiedPriceInr) ResolvePackagePricing(
        MailPackagePlan pkg,
        string billingCycle)
    {
        var usdRaw = !string.IsNullOrWhiteSpace(pkg.UsdPriceDisplay) ? pkg.UsdPriceDisplay : pkg.PriceDisplay;
        if (IsQuoteOnlyPrice(pkg.PriceDisplay))
        {
            return (pkg.PriceDisplay, usdRaw, pkg.BillingPeriod, $"{pkg.Name} ({pkg.PriceDisplay})", pkg.PriceDisplay);
        }

        var monthlyInr = ParseMonthlyRate(pkg.PriceDisplay);
        var enIn = CultureInfo.GetCultureInfo("en-IN");

        if (NormalizeBillingCycle(billingCycle) == "yearly")
        {
            var annualInr = monthlyInr * 10m;
            var saveInr = Math.Round(annualInr * 0.25m);
            var strikeInr = annualInr + saveInr;
            var annualInrText = annualInr.ToString("N0", enIn);
            var strikeInrText = strikeInr.ToString("N0", enIn);
            var saveInrText = saveInr.ToString("N0", enIn);
            var priceInr = $"₹{annualInrText} / year";
            var periodInr = $"Was ₹{strikeInrText} · Save ₹{saveInrText} (20% off)";
            var optionInr = $"{pkg.Name} (₹{annualInrText} / year)";
            var verifiedPriceInr = $"₹{annualInrText} / year (Was ₹{strikeInrText} · Save 20%)";

            var annualUsd = Math.Round(annualInr / 75m, 2);
            var annualUsdText = annualUsd.ToString("N2", CultureInfo.InvariantCulture);
            var priceUsd = $"${annualUsdText} / year";

            return (priceInr, priceUsd, periodInr, optionInr, verifiedPriceInr);
        }

        var saveMonthlyInr = Math.Round(monthlyInr * 0.25m);
        var strikeMonthlyInr = monthlyInr + saveMonthlyInr;
        var monthlyInrText = monthlyInr.ToString("N0", enIn);
        var strikeMonthlyInrText = strikeMonthlyInr.ToString("N0", enIn);
        var saveMonthlyInrText = saveMonthlyInr.ToString("N0", enIn);
        var monthlyPeriodInr = $"Was ₹{strikeMonthlyInrText} · Save ₹{saveMonthlyInrText} (20% off)";
        var monthlyUsdVal = Math.Round(monthlyInr / 75m, 2);
        return (
            $"₹{monthlyInrText} / month",
            $"${monthlyUsdVal.ToString("N2", CultureInfo.InvariantCulture)} / month",
            monthlyPeriodInr,
            $"{pkg.Name} (₹{monthlyInrText} / month)",
            $"₹{monthlyInrText} / month (Was ₹{strikeMonthlyInrText} · Save 20%)");
    }

    private static string GenerateReferenceCode()
    {
        var randomDigits = RandomNumberGenerator.GetInt32(1000, 9999);
        return $"SMS-{DateTime.UtcNow:yyyyMMdd}-{randomDigits}";
    }
}
using Microsoft.AspNetCore.Mvc;
using SuperMailServers.Mvc.Models;
using SuperMailServers.Mvc.Services;

namespace SuperMailServers.Mvc.Controllers;

public class MailServerController : Controller
{
    private readonly IMailCatalogService _catalog;

    public MailServerController(IMailCatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var model = BuildPageViewModel(
            _catalog,
            TempData["EnquirySuccess"] as bool?,
            TempData["EnquiryRef"]?.ToString(),
            TempData["EnquiryMessage"]?.ToString(),
            "/MailServer");
        return View(model);
    }

    internal static MailServerPageViewModel BuildPageViewModel(
        IMailCatalogService catalog,
        bool? enquirySubmitted = null,
        string? enquiryRef = null,
        string? enquiryMessage = null,
        string returnUrl = "/")
    {
        var offering = catalog.GetMailServerOffering();
        return new MailServerPageViewModel
        {
            Service = offering,
            EnquiryForm = MailServiceEnquiryController.BuildEmbeddedViewModel(
                catalog, offering.Slug, enquirySubmitted, enquiryRef, enquiryMessage, returnUrl),
            FaqSection = new FaqSectionViewModel
            {
                Eyebrow = "GOT QUESTIONS?",
                Heading = "Frequently Asked Questions",
                Subtitle = "Clear answers on SMTP/email campaign servers, dedicated IPs, warm-up, deliverability, pricing and compliance.",
                SearchPlaceholder = "Search mail server FAQs (e.g., SMTP, IP warm-up, DKIM, bounce, volume)...",
                Categories = catalog.GetMailServerFaqCategories(),
                Items = offering.Faqs,
                AccordionId = "mailServerFaqAccordion"
            }
        };
    }
}

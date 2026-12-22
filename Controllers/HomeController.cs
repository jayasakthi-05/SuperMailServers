using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SuperMailServers.Mvc.Models;
using SuperMailServers.Mvc.Services;

namespace SuperMailServers.Mvc.Controllers;

public class HomeController : Controller
{
    private readonly IMailCatalogService _catalog;

    public HomeController(IMailCatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var model = MailServerController.BuildPageViewModel(
            _catalog,
            TempData["EnquirySuccess"] as bool?,
            TempData["EnquiryRef"]?.ToString(),
            TempData["EnquiryMessage"]?.ToString(),
            "/");
        return View("~/Views/MailServer/Index.cshtml", model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Terms()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

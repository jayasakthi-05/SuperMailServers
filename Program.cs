using System.Threading.RateLimiting;
using Celexsa.Utilities.Integrations;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using SuperMailServers.Services;

var builder = WebApplication.CreateBuilder(args);

var appDataFolder = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(appDataFolder);

var keysFolder = Path.Combine(appDataFolder, "DataProtection-Keys");
Directory.CreateDirectory(keysFolder);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("SuperMailServers");

builder.Services.AddSingleton<IMailCatalogService, MailCatalogService>();
builder.Services.AddSingleton<IEnquiryStorageService, JsonEnquiryStorageService>();
builder.Services.AddScoped<IMailNotificationService, SmtpEmailNotificationService>();
builder.Services.AddControllersWithViews();

// 1. Configure SmtpOptions and register IEmailService
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

// 2. Register Rate Limiter
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Limit to 3 submissions per 5 minutes per IP address (shared by all three forms)
    options.AddPolicy("InquiryLimit", httpContext =>
    {
        // GET requests to the same pages are never limited.
        if (!HttpMethods.IsPost(httpContext.Request.Method))
            return RateLimitPartition.GetNoLimiter("get");

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0 // Immediately reject excess requests
            });
    });

    // Show a readable message instead of a blank 429 page.
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/html; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "<!DOCTYPE html><meta name=\"viewport\" content=\"width=device-width\"><title>Please wait</title>" +
            "<p style=\"font-family:sans-serif;margin:40px\">Too many submissions. Please wait 5 minutes and try again, " +
            "or call " + AppConstants.SupportPhone + ". <a href=\"javascript:history.back()\">Go back</a></p>",
            cancellationToken);
    };
});

// 3. Real visitor IP behind Cloudflare / a reverse proxy (settings: "Proxy" section)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    var clientIpHeader = builder.Configuration["Proxy:ClientIpHeader"];
    if (!string.IsNullOrWhiteSpace(clientIpHeader))
        options.ForwardedForHeaderName = clientIpHeader;

    foreach (var network in builder.Configuration.GetSection("Proxy:TrustedNetworks").Get<string[]>() ?? [])
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});

var app = builder.Build();

// Must run first, so that everything after it sees the visitor's real IP.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();

// 4. Enable Rate Limiter (must be after UseRouting)
app.UseRateLimiter();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "mail-server",
    pattern: "MailServer",
    defaults: new { controller = "MailServer", action = "Index" });

app.MapControllerRoute(
    name: "mail-server-kebab",
    pattern: "mail-server",
    defaults: new { controller = "MailServer", action = "Index" });

app.MapControllerRoute(
    name: "mail-management",
    pattern: "mail-management",
    defaults: new { controller = "MailManagement", action = "Index" });

app.MapControllerRoute(
    name: "mail-management-pascal",
    pattern: "MailManagement",
    defaults: new { controller = "MailManagement", action = "Index" });

app.MapControllerRoute(
    name: "mail-migration",
    pattern: "mail-migration",
    defaults: new { controller = "MailMigration", action = "Index" });

app.MapControllerRoute(
    name: "mail-migration-pascal",
    pattern: "MailMigration",
    defaults: new { controller = "MailMigration", action = "Index" });

app.MapControllerRoute(
    name: "contact",
    pattern: "contact",
    defaults: new { controller = "MailServiceEnquiry", action = "Index" });

app.MapControllerRoute(
    name: "mail-service-enquiry",
    pattern: "MailServiceEnquiry",
    defaults: new { controller = "MailServiceEnquiry", action = "Index" });

app.MapControllerRoute(
    name: "privacy-policy",
    pattern: "privacy-policy",
    defaults: new { controller = "Home", action = "Privacy" });

app.MapControllerRoute(
    name: "terms-and-conditions",
    pattern: "terms-and-conditions",
    defaults: new { controller = "Home", action = "Terms" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
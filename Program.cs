using Microsoft.AspNetCore.DataProtection;
using SuperMailServers.Mvc.Services;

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

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();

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

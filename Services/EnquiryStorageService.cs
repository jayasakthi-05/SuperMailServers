using System.Text.Json;
using SuperMailServers.Mvc.Models;

namespace SuperMailServers.Mvc.Services;

/// <summary>
/// Persists verified service and migration enquiries locally in App_Data.
/// </summary>
public interface IEnquiryStorageService
{
    Task SaveServiceEnquiryAsync(MailServiceEnquiry enquiry, CancellationToken cancellationToken = default);
    Task SaveMigrationEnquiryAsync(MailMigrationEnquiry enquiry, CancellationToken cancellationToken = default);
    Task SaveManagementEnquiryAsync(MailManagementEnquiry enquiry, CancellationToken cancellationToken = default);
}

public class JsonEnquiryStorageService : IEnquiryStorageService
{
    private static readonly SemaphoreSlim WriteLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _appDataFolder;

    public JsonEnquiryStorageService(IWebHostEnvironment env)
    {
        _appDataFolder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(_appDataFolder);
    }

    public Task SaveServiceEnquiryAsync(MailServiceEnquiry enquiry, CancellationToken cancellationToken = default) =>
        AppendLineAsync("mail-service-enquiries.jsonl", enquiry, cancellationToken);

    public Task SaveMigrationEnquiryAsync(MailMigrationEnquiry enquiry, CancellationToken cancellationToken = default) =>
        AppendLineAsync("mail-migration-enquiries.jsonl", enquiry, cancellationToken);

    public Task SaveManagementEnquiryAsync(MailManagementEnquiry enquiry, CancellationToken cancellationToken = default) =>
        AppendLineAsync("mail-management-enquiries.jsonl", enquiry, cancellationToken);

    private async Task AppendLineAsync<T>(string fileName, T record, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_appDataFolder, fileName);
        var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;

        await WriteLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(path, line, cancellationToken);
        }
        finally
        {
            WriteLock.Release();
        }
    }
}

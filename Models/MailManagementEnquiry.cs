using System.ComponentModel.DataAnnotations;

namespace SuperMailServers.Models;

/// <summary>
/// Persistent record storing Managed Mail Server onboarding callback requests.
/// </summary>
public class MailManagementEnquiry
{
    public string ReferenceCode { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CurrentMailProvider { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string SupportLevel { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? WorkloadNotes { get; set; }

    public bool ConsentAccepted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(64)]
    public string? ClientIpAddress { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace SuperMailServers.Mvc.Models;

/// <summary>
/// Persistent record storing SMTP / campaign mail migration enquiries.
/// </summary>
public class MailMigrationEnquiry
{
    public string ReferenceCode { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string CompanyName { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CurrentSmtpProvider { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string DestinationMailService { get; set; } = string.Empty;

    [MaxLength(80)]
    public string MonthlyEmailVolume { get; set; } = string.Empty;

    [MaxLength(80)]
    public string? ApproximateListSize { get; set; }

    [MaxLength(300)]
    public string AssetsToMigrate { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? PreferredSchedule { get; set; }

    [MaxLength(2000)]
    public string? AdditionalRequirements { get; set; }

    public bool ConsentAccepted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(64)]
    public string? ClientIpAddress { get; set; }
}

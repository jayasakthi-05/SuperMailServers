using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SuperMailServers.Validation;

namespace SuperMailServers.Models;

/// <summary>
/// ViewModel for the dedicated /mail-migration page and migration enquiry form.
/// </summary>
public class MailMigrationViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(120)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Company")]
    public string? CompanyName { get; set; }

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(180)]
    [Display(Name = "Email")]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a country code.")]
    [StringLength(10)]
    [Display(Name = "Country Code")]
    public string CountryCode { get; set; } = "IN";

    [StringLength(30)]
    [Display(Name = "Phone Number")]
    public string? PhoneNational { get; set; }

    [Required(ErrorMessage = "Please enter your phone number.")]
    [InternationalPhone(ErrorMessage = "Please enter a valid phone number for the selected country.")]
    [StringLength(25, ErrorMessage = "Please enter a valid phone number for the selected country.")]
    [Display(Name = "Phone Number")]
    public string ContactNumber { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Country")]
    public string? Country { get; set; }

    [Required(ErrorMessage = "Please select your current ESP or SMTP provider.")]
    [Display(Name = "Current ESP / SMTP Provider")]
    public string CurrentSmtpProvider { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select the Mail Server tier you want to move to.")]
    [Display(Name = "Mail Server Tier You Want to Move To")]
    public string DestinationMailService { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your estimated monthly email volume.")]
    [StringLength(80)]
    [RegularExpression(@"^(?!.*@)(?:[Uu]nder|[Oo]ver|[Aa]round|[Aa]pprox\.?|[Uu]p\s+to)?\s*[<>~]?\s*\d[\d,.]*(?:\s*[KkMm]|\s*[Mm]illion|\s*[Tt]housand)?(?:\s*[-–]\s*\d[\d,.]*(?:\s*[KkMm]|\s*[Mm]illion|\s*[Tt]housand)?)?\s*\+?\s*(?:[Ee]mails?|[Mm]sgs?|[Mm]essages?)?(?:\s*(?:/|[Pp]er)\s*(?:[Mm]o|[Mm]onth))?\s*$", ErrorMessage = "Please enter a valid monthly email volume (e.g. 500,000 or 500,000 emails / month).")]
    [Display(Name = "Estimated Monthly Email Volume")]
    public string MonthlyEmailVolume { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Approximate Subscriber / List Size")]
    public string? ApproximateListSize { get; set; }

    [Display(Name = "What would you like to migrate?")]
    public List<string> SelectedDataTypes { get; set; } = [];

    [StringLength(120)]
    [Display(Name = "Preferred Migration & Warm-Up Schedule")]
    public string? PreferredSchedule { get; set; }

    [StringLength(2000)]
    [Display(Name = "Additional Requirements / Message")]
    public string? AdditionalRequirements { get; set; }

    [Display(Name = "Consent")]
    public bool ConsentAccepted { get; set; }

    [ValidateNever]
    public IReadOnlyList<string> CurrentProviderOptions { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<string> DestinationServiceOptions { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<string> ListSizeOptions { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<string> DataTypeOptions { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<string> ScheduleOptions { get; set; } = [];
    [ValidateNever]
    public FaqSectionViewModel? FaqSection { get; set; }

    public bool IsSubmittedSuccessfully { get; set; }
    public string? ReferenceCode { get; set; }
    public string? StatusMessage { get; set; }
}

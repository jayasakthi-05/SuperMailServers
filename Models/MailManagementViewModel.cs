using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SuperMailServers.Validation;

namespace SuperMailServers.Models;

/// <summary>
/// ViewModel for the /mail-management page including FAQs and the onboarding callback form.
/// </summary>
public class MailManagementViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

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

    [Required(ErrorMessage = "Please select your current mail provider.")]
    [Display(Name = "Current Mail Provider")]
    public string CurrentMailProvider { get; set; } = "SuperMailServers";

    [Required(ErrorMessage = "Please select a support level.")]
    [Display(Name = "Support Level")]
    public string SupportLevel { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Mail Server & Deliverability Notes")]
    public string? WorkloadNotes { get; set; }

    [Display(Name = "Consent")]
    public bool ConsentAccepted { get; set; }

    [ValidateNever]
    public IReadOnlyList<string> ProviderOptions { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<string> SupportLevelOptions { get; set; } = [];

    [ValidateNever]
    public FaqSectionViewModel? FaqSection { get; set; }

    public bool IsSubmittedSuccessfully { get; set; }
    public string? ReferenceCode { get; set; }
    public string? StatusMessage { get; set; }
}

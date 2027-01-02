using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SuperMailServers.Validation;

namespace SuperMailServers.Models;

/// <summary>
/// ViewModel for the common /contact (/MailServiceEnquiry) contact and enquiry form.
/// Package price is resolved exclusively server-side; migration fields stay separated on /mail-migration.
/// </summary>
public class MailServiceEnquiryViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "Company name cannot exceed 150 characters.")]
    [Display(Name = "Company Name")]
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

    [Required(ErrorMessage = "Please select a mail server solution.")]
    [Display(Name = "Selected Mail Solution")]
    public string SelectedServiceSlug { get; set; } = "mail-server";

    [Display(Name = "Selected Pricing Package")]
    public string? SelectedPackageSlug { get; set; }

    [Range(1, 100, ErrorMessage = "Please enter at least 1 server node.")]
    [Display(Name = "Number of Server Nodes")]
    public int? ServersRequired { get; set; } = 1;

    [StringLength(20)]
    public string BillingCycle { get; set; } = "both";

    // Server-resolved read-only display fields (never bound/trusted on POST)
    [ValidateNever]
    public string ResolvedServiceName { get; set; } = string.Empty;
    [ValidateNever]
    public string ResolvedPackageName { get; set; } = string.Empty;
    [ValidateNever]
    public string ResolvedPackagePrice { get; set; } = string.Empty;
    [ValidateNever]
    public string ResolvedPackageUsdPrice { get; set; } = string.Empty;
    [ValidateNever]
    public string ResolvedBillingPeriod { get; set; } = string.Empty;
    [ValidateNever]
    public string ResolvedInclusionBadge { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Message cannot exceed 2000 characters.")]
    [Display(Name = "Message")]
    public string? AdditionalRequirements { get; set; }

    [Display(Name = "Consent")]
    public bool ConsentAccepted { get; set; }

    public string? ReturnUrl { get; set; }

    public bool HasPreselectedSolution { get; set; }

    [ValidateNever]
    public IReadOnlyList<MailServiceOffering> AvailableServices { get; set; } = [];

    public bool IsSubmittedSuccessfully { get; set; }
    public string? ReferenceCode { get; set; }
    public string? StatusMessage { get; set; }
}

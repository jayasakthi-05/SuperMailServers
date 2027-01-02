using System.ComponentModel.DataAnnotations;
using PhoneNumbers;

namespace SuperMailServers.Validation;

/// <summary>
/// Validates an international phone number in canonical E.164 format using libphonenumber-csharp.
/// Empty values pass so [Required] owns the missing-value error message.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class InternationalPhoneAttribute : ValidationAttribute
{
    private static readonly PhoneNumberUtil PhoneUtil = PhoneNumberUtil.GetInstance();

    public InternationalPhoneAttribute()
        : base("Please enter a valid phone number for the selected country.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
            return ValidationResult.Success;

        var raw = value.ToString()?.Trim();
        if (string.IsNullOrEmpty(raw))
            return ValidationResult.Success;

        if (!TryNormalizeToE164(raw, null, out _))
            return new ValidationResult(ErrorMessage ?? "Please enter a valid phone number for the selected country.");

        return ValidationResult.Success;
    }

    /// <summary>
    /// Validates a phone number (optionally against a default ISO-2 region) and outputs canonical E.164.
    /// </summary>
    public static bool TryNormalizeToE164(string? raw, string? regionIso, out string e164)
    {
        e164 = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        try
        {
            var region = string.IsNullOrWhiteSpace(regionIso) ? null : regionIso.Trim().ToUpperInvariant();
            var parsed = PhoneUtil.Parse(raw.Trim(), region);
            if (!PhoneUtil.IsValidNumber(parsed))
                return false;

            if (region is not null && !PhoneUtil.IsValidNumberForRegion(parsed, region))
            {
                // Allow shared calling-code regions like US/CA (+1) only when calling code matches
                if (parsed.CountryCode != PhoneUtil.GetCountryCodeForRegion(region))
                    return false;
            }

            e164 = PhoneUtil.Format(parsed, PhoneNumberFormat.E164);
            return true;
        }
        catch (NumberParseException)
        {
            return false;
        }
    }

    /// <summary>
    /// Extracts the national significant number for re-populating the national input after a failed POST.
    /// </summary>
    public static string ExtractNationalNumber(string? e164OrRaw, string? regionIso)
    {
        if (string.IsNullOrWhiteSpace(e164OrRaw))
            return string.Empty;

        try
        {
            var region = string.IsNullOrWhiteSpace(regionIso) ? null : regionIso.Trim().ToUpperInvariant();
            var parsed = PhoneUtil.Parse(e164OrRaw.Trim(), region);
            return parsed.NationalNumber.ToString();
        }
        catch (NumberParseException)
        {
            return e164OrRaw.Trim().TrimStart('+');
        }
    }

    public static bool IsSupportedRegion(string? regionIso)
    {
        if (string.IsNullOrWhiteSpace(regionIso))
            return false;

        return PhoneUtil.GetSupportedRegions().Contains(regionIso.Trim().ToUpperInvariant());
    }
}

using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PhoneNumbers;
using SuperMailServers.Validation;

namespace Celexsa.Utilities.Integrations
{
    /// Server-side checks shared by all three enquiry forms. Errors go into ModelState,
    /// so the existing views show them under the matching field.
    public static class InputValidator
    {
        private static readonly Regex Dangerous = new(
            @"<\s*/?\s*(script|iframe|object|embed|svg|style|link|meta|img|form)\b|javascript\s*:|vbscript\s*:|data\s*:\s*text/html|\bon(error|load|click|mouseover|focus|submit)\s*=",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private const string ManualPrefixError = "Please select your country code from the dropdown and enter only your phone number.";

        public static void CheckContact(
            this ModelStateDictionary state,
            string? fullName,
            string? email,
            string? phone,
            string? countryIso = null,
            string? phoneNational = null)
        {
            var name = fullName?.Trim() ?? string.Empty;
            if (name.Length > 0 && (name.Length < 2 || name.Length > 100 || !Regex.IsMatch(name, @"^[\p{L}\p{M} .,'’-]+$")))
                Add(state, "FullName", "Please enter a valid name (2 to 100 letters).");

            var mail = email?.Trim() ?? string.Empty;
            if (mail.Length > 0 && (mail.Length > 150
                    || !MailAddress.TryCreate(mail, out var parsed)
                    || !string.Equals(parsed.Address, mail, StringComparison.OrdinalIgnoreCase)
                    || !Regex.IsMatch(mail, @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")))
                Add(state, "BusinessEmail", "Please enter a valid email address.");

            var national = phoneNational?.Trim() ?? string.Empty;
            if (national.StartsWith('+'))
            {
                Add(state, "ContactNumber", ManualPrefixError);
                return;
            }

            if (!string.IsNullOrWhiteSpace(countryIso))
            {
                var iso = countryIso.Trim().ToUpperInvariant();
                if (!InternationalPhoneAttribute.IsSupportedRegion(iso))
                {
                    Add(state, "ContactNumber", "Please select a valid country code from the dropdown.");
                    return;
                }

                if (national.Length > 0)
                {
                    var phoneUtil = PhoneNumberUtil.GetInstance();
                    var dialCode = phoneUtil.GetCountryCodeForRegion(iso).ToString();
                    var digits = new string(national.Where(char.IsDigit).ToArray());

                    if (national.StartsWith("00" + dialCode, StringComparison.Ordinal))
                    {
                        Add(state, "ContactNumber", ManualPrefixError);
                        return;
                    }

                    if (!InternationalPhoneAttribute.TryNormalizeToE164(national, iso, out _))
                    {
                        Add(state, "ContactNumber", "Please enter a valid phone number for the selected country.");
                        return;
                    }

                    try
                    {
                        var parsedNat = phoneUtil.Parse(national, iso);
                        if (digits == dialCode + parsedNat.NationalNumber.ToString())
                        {
                            Add(state, "ContactNumber", ManualPrefixError);
                            return;
                        }
                    }
                    catch (NumberParseException)
                    {
                        Add(state, "ContactNumber", "Please enter a valid phone number for the selected country.");
                        return;
                    }
                }
            }

            var number = phone?.Trim() ?? string.Empty;
            if (number.Length == 0)
                return;

            var regionHint = !string.IsNullOrWhiteSpace(countryIso) && InternationalPhoneAttribute.IsSupportedRegion(countryIso)
                ? countryIso.Trim().ToUpperInvariant()
                : null;

            if (!InternationalPhoneAttribute.TryNormalizeToE164(number, regionHint, out _))
                Add(state, "ContactNumber", "Please enter a valid phone number for the selected country.");
        }

        public static string FormatFullPhoneNumber(string? countryIso, string? phone)
        {
            if (InternationalPhoneAttribute.TryNormalizeToE164(phone, countryIso, out var e164))
                return e164;

            return phone?.Trim() ?? string.Empty;
        }

        /// Single-line text: no control characters, no angle brackets, no script content.
        public static void CheckLine(this ModelStateDictionary state, string key, string? value)
        {
            var text = value?.Trim() ?? string.Empty;
            if (text.Any(char.IsControl) || text.Contains('<') || text.Contains('>') || Dangerous.IsMatch(text))
                Add(state, key, "This field contains invalid characters.");
        }

        /// Multi-line text: new lines and tabs are allowed.
        public static void CheckMessage(this ModelStateDictionary state, string key, string? value)
        {
            var text = value?.Trim() ?? string.Empty;
            if (text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')) || Dangerous.IsMatch(text))
                Add(state, key, "The message contains invalid or unsafe content.");
        }

        /// Drop-down value must be one of the options the page offered.
        public static void CheckOption(this ModelStateDictionary state, string key, string? value, IReadOnlyList<string> allowed)
        {
            if (!string.IsNullOrWhiteSpace(value) && !allowed.Contains(value))
                Add(state, key, "Please select a valid option.");
        }

        private static void Add(ModelStateDictionary state, string key, string message)
        {
            if (state.GetFieldValidationState(key) != ModelValidationState.Invalid)
                state.AddModelError(key, message);
        }
    }
}

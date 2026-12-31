using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Celexsa.Utilities.Integrations
{
    /// Server-side checks shared by all three enquiry forms. Errors go into ModelState,
    /// so the existing views show them under the matching field.
    public static class InputValidator
    {
        private static readonly Regex Dangerous = new(
            @"<\s*/?\s*(script|iframe|object|embed|svg|style|link|meta|img|form)\b|javascript\s*:|vbscript\s*:|data\s*:\s*text/html|\bon(error|load|click|mouseover|focus|submit)\s*=",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static void CheckContact(this ModelStateDictionary state, string? fullName, string? email, string? phone)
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

            var number = phone?.Trim() ?? string.Empty;
            var digits = number.Count(char.IsDigit);
            if (number.Length > 0 && (number.Length > 25 || digits < 7 || digits > 15 || !Regex.IsMatch(number, @"^[+\d \-()]+$")))
                Add(state, "ContactNumber", "Please enter a valid phone number (7 to 15 digits).");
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

namespace Celexsa.Utilities.Integrations
{
    public static class AppConstants
    {
        public const string DefaultEmailSubjectCompany = "[SuperMailServers] {formLabel} from {FullName} on {now} (Ref {ReferenceCode})";
        public const string DefaultEmailSubjectUser = "Thank you for your inquiry, {FullName}! [SuperMailServers]";
        public const string DefaultCompanyEmail = "contact@supermailservers.com";
        public const string DefaultBaseUrl = "https://supermailservers.com";
        public const string SupportPhone = "+91 7401 6666 33";
        public const string HTML_Email_Inquiry_Company = "Templates/Email_Inquiry_Company.htm";
        public const string HTML_Email_ThankYou_Customer = "Templates/Email_ThankYou_Customer.htm";
    }
}
using SuperMailServers.Mvc.Models;

namespace SuperMailServers.Mvc.Services;

/// <summary>
/// Server-side catalog of SuperMailServers SMTP & Email Campaign Server offerings,
/// INR/USD pricing tiers, architectural highlights, and categorized FAQs.
/// </summary>
public class MailCatalogService : IMailCatalogService
{
    private static readonly IReadOnlyList<string> MailServerFaqCategories =
    [
        "All FAQs",
        "General Questions",
        "SMTP & Campaign Hosting",
        "Deliverability & Features",
        "Pricing and Plans",
        "Compliance and Support"
    ];

    private static readonly IReadOnlyList<string> ExistingSmtpProviders =
    [
        "SendGrid",
        "Amazon SES",
        "Mailgun",
        "Brevo (Sendinblue)",
        "Mailchimp / Mandrill",
        "Postmark",
        "SparkPost",
        "Self-Hosted Postfix / Exim / PowerMTA",
        "MailWizz / Mautic / Listmonk",
        "cPanel / Shared Hosting SMTP",
        "Other ESP or SMTP Provider",
        "Starting Fresh (No Existing Sending Server)"
    ];

    private readonly MailServiceOffering _mailServerOffering;
    private readonly MailServiceOffering _mailManagementOffering;
    private readonly Dictionary<string, MailServiceOffering> _bySlug;

    public MailCatalogService()
    {
        _mailServerOffering = BuildMailServerOffering();
        _mailManagementOffering = BuildMailManagementOffering();
        _bySlug = new Dictionary<string, MailServiceOffering>(StringComparer.OrdinalIgnoreCase)
        {
            [_mailServerOffering.Slug] = _mailServerOffering,
            [_mailManagementOffering.Slug] = _mailManagementOffering
        };
    }

    public MailServiceOffering GetMailServerOffering() => _mailServerOffering;

    public IReadOnlyList<MailServiceOffering> GetAllOfferings() => [_mailServerOffering, _mailManagementOffering];

    public MailServiceOffering? GetOfferingBySlug(string? slug) =>
        !string.IsNullOrWhiteSpace(slug) && _bySlug.TryGetValue(slug.Trim(), out var found) ? found : null;

    public MailPackagePlan? GetPackageBySlug(string serviceSlug, string? packageSlug)
    {
        if (string.IsNullOrWhiteSpace(packageSlug))
        {
            return null;
        }

        var offering = GetOfferingBySlug(serviceSlug);
        return offering?.Packages.FirstOrDefault(p =>
            string.Equals(p.Slug, packageSlug.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<string> GetMailServerFaqCategories() => MailServerFaqCategories;

    public IReadOnlyList<string> GetExistingSmtpProviderOptions() => ExistingSmtpProviders;

    private static MailServiceOffering BuildMailServerOffering() => new()
    {
        Slug = "mail-server",
        Name = "Mail Server",
        Tagline = "Private Bulk Mailing & Transactional SMTP Infrastructure Built Around Your Sending Domains.",
        ShortDescription = "Isolated high-throughput SMTP and email campaign servers with dedicated IPv4 addresses, verified PTR (rDNS), automated bounce/FBL handling and full SPF, DKIM and DMARC alignment.",
        OverviewHeading = "Dedicated SMTP & Email Campaign Servers Built for High-Volume Delivery",
        OverviewBody = "Your campaigns and transactional notifications should never share sending IPs or outbound relay queues with unrelated senders. SuperMailServers provisions private SMTP and email campaign servers sized for predictable bulk throughput, complete with dedicated IPv4 addresses and verified reverse DNS (PTR), authenticated SMTP/API relay, automated bounce and feedback-loop processing, and full SPF, DKIM and DMARC alignment configuration.",
        BestSuitedFor = "E-commerce & D2C brands, SaaS platforms, digital marketing agencies, newsletter publishers and enterprises sending opt-in campaigns or high-volume transactional email.",
        RouteUrl = "/MailServer",
        IconClass = "bi-send-check",
        LogoImagePath = "/images/logos/mail-server.svg",
        HeroImagePath = "/images/mail-server-hero.jpg",
        InclusionNote = "Every SuperMailServers package includes unlimited subscribers, unlimited email lists, list segmentation, custom fields, autoresponders, bounce and unsubscribe handling, own domain sender address, preconfigured SMTP, REST API & webhook events, and Email Campaign Software.",
        KeyFeatures =
        [
            "Private Dedicated SMTP & Campaign Server Node",
            "Dedicated IPv4 Address(es) with Verified rDNS (PTR)",
            "Authenticated SMTP Relay (TLS 1.3 · Ports 587 / 465)",
            "HTTP / REST Relay API & Webhook Events Ready",
            "2048-Bit RSA DKIM Signing & Domain Alignment",
            "SPF, DMARC & Custom SSL Tracking Domains",
            "Campaign List, Segmentation & Unsubscribe Ready",
            "Automated Hard & Soft Bounce Processing",
            "Feedback Loop (FBL) & Suppression List Handling",
            "ISP-Aware Queue Throttling & IP Rotation Pools",
            "Real-Time Delivery Logs & RBL Blacklist Checks",
            "Guided 30-Day IP Warm-Up Schedule & Onboarding"
        ],
        Benefits =
        [
            new() { IconClass = "bi-hdd-network", Title = "Isolated Sending IP Reputation", Description = "Dedicated IPv4 addresses and verified PTR isolate your sending reputation." },
            new() { IconClass = "bi-lightning-charge", Title = "High-Throughput SMTP & API Relay", Description = "Connect CRMs, apps or campaign tools over authenticated SMTP (587/465) or API." },
            new() { IconClass = "bi-megaphone", Title = "Opt-In Campaign Stack Ready", Description = "Run newsletters, segmentation, autoresponders and unsubscribe workflows easily." },
            new() { IconClass = "bi-arrow-repeat", Title = "Automated Bounce & FBL Processing", Description = "Capture bounces, feedback loops (FBL) and suppression lists automatically." },
            new() { IconClass = "bi-patch-check", Title = "Complete DNS & Tracking Alignment", Description = "Configured with SPF, 2048-bit DKIM, DMARC alignment and SSL tracking links." },
            new() { IconClass = "bi-graph-up-arrow", Title = "Predictable Per-Server Economics", Description = "No per-subscriber markups—scale sending volume and lists with flat server tiers." },
            new() { IconClass = "bi-inbox", Title = "Inbound Routing & Parsing", Description = "Receive replies and incoming mail, then parse and route them into your workflows." },
            new() { IconClass = "bi-key", Title = "Multiple SMTP Credentials", Description = "Create separate SMTP credentials for each app, website or team on the relay." },
            new() { IconClass = "bi-shield-lock", Title = "Account Security Controls", Description = "Protect accounts with two-factor auth, secure API keys and automated alerts." },
            new() { IconClass = "bi-globe2", Title = "Multi-Domain Sender Rotation", Description = "Send from your own domain, with 5 rotating domains on higher-tier plans." },
            new() { IconClass = "bi-layout-text-window", Title = "Email Designer & Template Gallery", Description = "Build and reuse marketing or transactional emails using built-in templates." },
            new() { IconClass = "bi-speedometer2", Title = "Transparent Sending Limits", Description = "See hourly, daily and monthly sending allowances for each plan before you commit." }
        ],
        TechSpecs =
        [
            new() { IconClass = "bi-speedometer2", Title = "Sending Throughput", Description = "1,00,000 – 25,00,000 / mo" },
            new() { IconClass = "bi-send-check", Title = "SMTP & Campaign Ready", Description = "Ports 587/465, API & Web UI" },
            new() { IconClass = "bi-patch-check", Title = "Deliverability Auth", Description = "PTR, SPF, DKIM & DMARC" },
            new() { IconClass = "bi-shield-check", Title = "Hygiene & Monitoring", Description = "Bounce, FBL & RBL Alerts" },
            new() { IconClass = "bi-shield-lock", Title = "Account Security", Description = "2FA, API Keys & Access Alerts" },
            new() { IconClass = "bi-hdd-network", Title = "IP & Warm-Up Ready", Description = "Shared or Dedicated IP + 500h" }
        ],
        Audiences =
        [
            new() { IconClass = "bi-bag-check", Title = "E-Commerce & D2C Brands", Description = "Deliver order receipts, cart recovery and opt-in campaigns reliably." },
            new() { IconClass = "bi-code-square", Title = "SaaS & App Developers", Description = "Route OTPs, billing alerts and password resets over low-latency SMTP or API." },
            new() { IconClass = "bi-megaphone", Title = "Digital Marketing Agencies", Description = "Isolate client brands on dedicated sending domains and IPs without overlap." },
            new() { IconClass = "bi-newspaper", Title = "Media & Newsletter Publishers", Description = "Dispatch high-volume daily or weekly editorial editions on flat server pricing." },
            new() { IconClass = "bi-diagram-3", Title = "Multi-Brand Enterprises", Description = "Separate transactional and promotional domain pools across brand teams." },
            new() { IconClass = "bi-sliders", Title = "Growth & RevOps Teams", Description = "Connect MailWizz, Listmonk or Mautic to tuned high-throughput MTA pools." },
            new() { IconClass = "bi-rocket-takeoff", Title = "Startups & SMBs", Description = "Start with a quick, no-code SMTP setup and grow into higher sending volumes." },
            new() { IconClass = "bi-building-check", Title = "Enterprises Sending at Scale", Description = "Run high-volume email delivery without managing raw server infrastructure." },
            new() { IconClass = "bi-bullseye", Title = "Marketing Teams", Description = "Segment lists, personalise content and follow up with autoresponders." }
        ],
        Packages =
        [
            new MailPackagePlan
            {
                Slug = "basic",
                Name = "Basic",
                Tagline = "Essential opt-in email campaigns and preconfigured SMTP with 1,00,000 monthly emails.",
                PriceDisplay = "₹1,999 / server / mo",
                UsdPriceDisplay = "$24 / server / mo",
                BillingPeriod = "Billed monthly / annually · Excl. 18% GST",
                ThroughputCapacity = "1,00,000 / mo",
                StorageCapacity = "200 / hr · 4,000 / day",
                MailsPerHour = "200",
                MailsPerDay = "4,000",
                SupportedDomains = "Own Domain Sender Address",
                IpAllocation = "Shared",
                ServerType = "Shared",
                IpWarmup = "Not Required",
                SetupTime = "1 Day",
                SecuritySummary = "Shared IP · Shared Server · Bounce & Unsubscribe",
                BackupSummary = "IP Warmup: Not Required · Setup: 1 Day",
                SupportLevel = "Helpdesk Tickets",
                PlanInclusionBadge = "✓ 1,00,000 / mo · Shared IP · 1-Day Setup",
                Limitations = "Sending limits: 200 mails/hour, 4,000 mails/day, 1,00,000 mails/month. Shared IP & server.",
                IncludedFeatures =
                [
                    "Unlimited Subscribers & Unlimited Email List",
                    "List Segmentation & Custom Fields",
                    "Autoresponders & Email Campaign Software",
                    "Bounce & Unsubscribe Handling",
                    "Own Domain Sender Address, SMTP & REST API",
                    "Support: Helpdesk Tickets"
                ]
            },
            new MailPackagePlan
            {
                Slug = "business",
                Name = "Business",
                Tagline = "Higher hourly and daily sending throughput with segmentation, autoresponders, and email support.",
                PriceDisplay = "₹4,999 / server / mo",
                UsdPriceDisplay = "$60 / server / mo",
                BillingPeriod = "Billed monthly / annually · Excl. 18% GST",
                ThroughputCapacity = "2,50,000 / mo",
                StorageCapacity = "500 / hr · 10,000 / day",
                MailsPerHour = "500",
                MailsPerDay = "10,000",
                SupportedDomains = "Own Domain Sender Address",
                IpAllocation = "Shared",
                ServerType = "Shared",
                IpWarmup = "Not Required",
                SetupTime = "1 Day",
                SecuritySummary = "Shared IP · Shared Server · Bounce & Unsubscribe",
                BackupSummary = "IP Warmup: Not Required · Setup: 1 Day",
                SupportLevel = "Helpdesk Tickets & Email",
                PlanInclusionBadge = "✓ 2,50,000 / mo · Shared IP · Email Support",
                Limitations = "Sending limits: 500 mails/hour, 10,000 mails/day, 2,50,000 mails/month. Shared IP & server.",
                IncludedFeatures =
                [
                    "Unlimited Subscribers & Unlimited Email List",
                    "List Segmentation & Custom Fields",
                    "Autoresponders & Email Campaign Software",
                    "Bounce & Unsubscribe Handling",
                    "Own Domain Sender Address, SMTP & REST API",
                    "Support: Helpdesk Tickets & Email"
                ]
            },
            new MailPackagePlan
            {
                Slug = "professional",
                Name = "Professional",
                Tagline = "Send up to 5,00,000 emails monthly in your own domain name with live chat support.",
                PriceDisplay = "₹9,999 / server / mo",
                UsdPriceDisplay = "$120 / server / mo",
                BillingPeriod = "Billed monthly / annually · Excl. 18% GST",
                ThroughputCapacity = "5,00,000 / mo",
                StorageCapacity = "1,000 / hr · 20,000 / day",
                MailsPerHour = "1,000",
                MailsPerDay = "20,000",
                SupportedDomains = "1 Own Domain (send in your own domain name)",
                IpAllocation = "Shared",
                ServerType = "Shared",
                IpWarmup = "Not Required",
                SetupTime = "1 Day",
                SecuritySummary = "Shared IP · Shared Server · 1 Own Domain",
                BackupSummary = "IP Warmup: Not Required · Setup: 1 Day",
                SupportLevel = "Helpdesk Tickets, Email & Online Chat",
                PlanInclusionBadge = "✓ 5,00,000 / mo · 1 Own Domain · Online Chat",
                Limitations = "Sending limits: 1,000 mails/hour, 20,000 mails/day, 5,00,000 mails/month. Send emails in your own domain name.",
                IsHighlighted = true,
                HighlightBadge = "MOST POPULAR",
                IncludedFeatures =
                [
                    "Unlimited Subscribers & Unlimited Email List",
                    "List Segmentation, Custom Fields & Autoresponders",
                    "Bounce, Unsubscribe, SMTP & REST API",
                    "Send emails in your own domain name (1 Domain)",
                    "Email Campaign Software · 1-Day Setup",
                    "Support: Helpdesk Tickets, Email & Online Chat"
                ]
            },
            new MailPackagePlan
            {
                Slug = "enterprise",
                Name = "Enterprise",
                Tagline = "Dedicated high-volume mail server with 5 rotating domains, dedicated IP, and 500-hour IP warm-up.",
                PriceDisplay = "₹29,999 / server / mo",
                UsdPriceDisplay = "$360 / server / mo",
                BillingPeriod = "Billed monthly / annually · Excl. 18% GST",
                ThroughputCapacity = "25,00,000 / mo",
                StorageCapacity = "5,000 / hr · 1,00,000 / day",
                MailsPerHour = "5,000",
                MailsPerDay = "1,00,000",
                SupportedDomains = "5 Own Domains (on rotation)",
                IpAllocation = "Dedicated",
                ServerType = "Dedicated",
                IpWarmup = "500 Hours",
                SetupTime = "3 Days",
                SecuritySummary = "Dedicated IP · Dedicated Server · 5 Rotating Domains",
                BackupSummary = "IP Warmup: 500 Hours · Setup: 3 Days",
                SupportLevel = "Tickets, Email, Chat, Priority Email & Phone",
                PlanInclusionBadge = "✓ 25,00,000 / mo · Dedicated IP & Server · 5 Domains",
                Limitations = "Sending limits: 5,000 mails/hour, 1,00,000 mails/day, 25,00,000 mails/month. Dedicated IP & server with 500-hour IP warm-up.",
                IncludedFeatures =
                [
                    "Unlimited Subscribers, Email List & Segmentation",
                    "Custom Fields, Autoresponders & Bounce Handling",
                    "Send emails using 5 domain names (on rotation)",
                    "Dedicated IP & Server · SMTP, REST API & Webhooks",
                    "500 Hours IP Warmup · 3-Day Setup",
                    "Priority Email, Phone, Chat, Email & Tickets"
                ]
            }
        ],
        Faqs =
        [
            new FaqEntry { Id = "ms-1", Category = "General Questions", Question = "What is a Dedicated Mail Server from SuperMailServers?", Answer = "A Dedicated Mail Server from SuperMailServers is private SMTP and email campaign infrastructure provisioned exclusively for your organisation's sending domains, complete with dedicated IPv4 addresses, verified reverse DNS (PTR), bounce processing and full authentication control." },
            new FaqEntry { Id = "ms-2", Category = "General Questions", Question = "How is SuperMailServers different from SuperEmailServers?", Answer = "SuperEmailServers is designed for day-to-day person-to-person corporate mailboxes (webmail, IMAP/Outlook, team calendars). SuperMailServers is purpose-built for outbound SMTP relay, HTTP/REST API transactional emails, webhook events, and permission-based bulk email campaigns." },
            new FaqEntry { Id = "ms-3", Category = "General Questions", Question = "Why choose a dedicated SMTP/campaign server over shared cloud ESPs?", Answer = "Shared ESPs pool your sending reputation with thousands of unrelated marketers and charge escalating fees as subscriber lists grow. A dedicated Mail Server gives you isolated IPv4s, custom MTA throttling, full log visibility and predictable per-server pricing." },

            new FaqEntry { Id = "ms-4", Category = "SMTP & Campaign Hosting", Question = "What email volumes can each Mail Server package support?", Answer = "Basic supports 200 mails/hour, 4,000/day, and 1,00,000/month; Business supports 500/hour, 10,000/day, and 2,50,000/month; Professional supports 1,000/hour, 20,000/day, and 5,00,000/month; and Enterprise supports 5,000/hour, 1,00,000/day, and 25,00,000/month on a dedicated IP and server." },
            new FaqEntry { Id = "ms-5", Category = "SMTP & Campaign Hosting", Question = "Can I connect my existing CRM, SaaS app, or campaign software?", Answer = "Yes. Every server provides standard TLS-encrypted SMTP credentials (ports 587 and 465) as well as REST API endpoints, API keys, and webhook support so you can connect SaaS apps, WordPress, custom backends, or self-hosted campaign managers like MailWizz, Listmonk, Mautic, or Postal." },
            new FaqEntry { Id = "ms-6", Category = "SMTP & Campaign Hosting", Question = "Which packages include own sending domains and dedicated IPs?", Answer = "Basic and Business include an own-domain sender address on shared server infrastructure. Professional lets you send emails in your own domain name (1 domain), while Enterprise provides 5 rotating own domains, a dedicated IP, a dedicated server, and a 500-hour IP warm-up." },

            new FaqEntry { Id = "ms-7", Category = "Deliverability & Features", Question = "How do you handle IP warm-up and DNS authentication?", Answer = "Our engineers configure verified reverse DNS (PTR), matching HELO/EHLO hostnames, SPF, 2048-bit RSA DKIM signing, DMARC alignment and SSL-secured tracking domains. We also provide a structured 30-day IP warm-up ramp schedule so ISPs build positive trust in your new IPs." },
            new FaqEntry { Id = "ms-8", Category = "Deliverability & Features", Question = "Are bounce handling and feedback loops (FBL) included?", Answer = "Yes. Servers are configured with automated bounce mailboxes and webhook processors that classify hard and soft bounces, honour complaint feedback loops and automatically suppress unsubscribed or invalid addresses." },

            new FaqEntry { Id = "ms-9", Category = "Pricing and Plans", Question = "Why are Mail Server plans priced per server instead of per contact?", Answer = "High-volume senders and agencies often maintain large opt-in subscriber databases while sending targeted campaigns. Paying for dedicated compute, NVMe queue storage and IP pools per server avoids punitive subscriber-count markups." },
            new FaqEntry { Id = "ms-10", Category = "Pricing and Plans", Question = "Can we upgrade between Basic, Business, Professional, and Enterprise later?", Answer = "Yes. You can upgrade or scale anytime from Basic to Business, Professional, or Enterprise dedicated server infrastructure as your subscriber lists and campaign sending volume expand." },
            new FaqEntry { Id = "ms-11", Category = "Pricing and Plans", Question = "Are servers billed monthly or yearly?", Answer = "Both Monthly and Yearly billing cycles are available in the pricing toggle above. Choosing Yearly includes 2 months free (17% savings) with locked-in annual pricing." },

            new FaqEntry { Id = "ms-12", Category = "Compliance and Support", Question = "Does SuperMailServers allow unsolicited bulk email (spam)?", Answer = "No. All Mail Server deployments operate under a strict anti-spam Acceptable Use Policy. Servers may only be used for permission-based (opt-in) marketing lists, double-opt-in newsletters and legitimate transactional messages with functioning one-click unsubscribe links." },
            new FaqEntry { Id = "ms-13", Category = "Compliance and Support", Question = "Does a dedicated IP guarantee 100% inbox placement?", Answer = "A dedicated IP with verified PTR, SPF, DKIM and DMARC isolates your IP-level reputation from other senders. However, inbox vs. promotions/spam placement is always governed by recipient ISP algorithms, list consent quality, complaint rates and sender engagement." },
            new FaqEntry { Id = "ms-14", Category = "SMTP & Campaign Hosting", Question = "When should I use the REST API vs. SMTP Relay?", Answer = "Use the HTTP/REST API with bearer API keys for web applications, SaaS backends, and microservices that send high-throughput transactional emails over HTTPS, sync subscribers/lists programmatically, or receive real-time bounce, delivery, and complaint webhook callbacks without managing persistent SMTP sockets. Use authenticated SMTP relay (TLS ports 587 or 465) for legacy software, WordPress plugins, CRMs, or campaign tools that expect standard SMTP credentials." }
        ]
    };

    private static MailServiceOffering BuildMailManagementOffering() => new()
    {
        Slug = "mail-management",
        Name = "Mail Management",
        Tagline = "Ongoing SMTP Administration, IP Reputation Monitoring & Deliverability Care.",
        ShortDescription = "Scoped administration for sending domains, dedicated IP pools, DKIM rotation, bounce/FBL pipelines, and MTA maintenance.",
        OverviewHeading = "Ongoing Mail Server & Deliverability Management",
        OverviewBody = "Keep your dedicated SMTP and campaign infrastructure healthy, authenticated, and responsive with structured ongoing management.",
        BestSuitedFor = "Organisations operating dedicated SMTP and campaign nodes that want proactive deliverability and MTA administration.",
        RouteUrl = "/mail-management",
        IconClass = "bi-sliders2",
        LogoImagePath = "/images/logos/mail-server.svg",
        HeroImagePath = "/images/mail-management-hero.jpg",
        InclusionNote = "Management scope, response windows, and administrator permissions are confirmed in writing before onboarding.",
        KeyFeatures = [],
        Benefits = [],
        TechSpecs = [],
        Audiences = [],
        Faqs = [],
        Packages =
        [
            new MailPackagePlan
            {
                Slug = "essential",
                Name = "Essential Care",
                Tagline = "Core SMTP domain onboarding, DNS checks, and authorised configuration updates.",
                PriceDisplay = "Scoped Quote",
                UsdPriceDisplay = "Scoped Quote",
                BillingPeriod = "Confirmed based on node count & scope",
                ThroughputCapacity = "Single node / standard pools",
                StorageCapacity = "Queue & config checks",
                SupportedDomains = "Up to 5 sending domains",
                SecuritySummary = "PTR, SPF, DKIM & DMARC verification",
                BackupSummary = "Scheduled config snapshot checks",
                SupportLevel = "Essential Mail Management scope",
                PlanInclusionBadge = "✓ Scoped SMTP Admin · DNS & PTR Care · Authorised Changes",
                Limitations = "Scope depends on MTA platform and agreed admin permissions.",
                IncludedFeatures = []
            },
            new MailPackagePlan
            {
                Slug = "growth",
                Name = "Growth Care",
                Tagline = "Proactive RBL monitoring, IP warm-up tuning, bounce/FBL rules & campaign stack care.",
                PriceDisplay = "Scoped Quote",
                UsdPriceDisplay = "Scoped Quote",
                BillingPeriod = "Confirmed based on IP pools & volume",
                ThroughputCapacity = "Multi-IP campaign pools",
                StorageCapacity = "Queue & log housekeeping",
                SupportedDomains = "Unlimited sending domains",
                SecuritySummary = "DKIM rotation, RBL alerts & ISP throttling",
                BackupSummary = "Automated config & suppression backups",
                SupportLevel = "Growth Mail Management scope",
                PlanInclusionBadge = "✓ Proactive RBL Monitoring · 30-Day Warm-Up Tuning · Bounce & FBL",
                Limitations = "Scope depends on MTA platform and agreed admin permissions.",
                IsHighlighted = true,
                IncludedFeatures = []
            },
            new MailPackagePlan
            {
                Slug = "complete",
                Name = "Complete Care",
                Tagline = "Dedicated deliverability coordination across multi-node clusters and separated IP pools.",
                PriceDisplay = "Scoped Quote",
                UsdPriceDisplay = "Scoped Quote",
                BillingPeriod = "Confirmed for multi-node / cluster scope",
                ThroughputCapacity = "Enterprise multi-node clusters",
                StorageCapacity = "Full cluster queue & log care",
                SupportedDomains = "Multi-brand isolated pools",
                SecuritySummary = "Full MTA tuning, DMARC review & RBL remediation",
                BackupSummary = "Cluster replication & snapshot verification",
                SupportLevel = "Complete Mail Management scope",
                PlanInclusionBadge = "✓ Dedicated Deliverability Care · Multi-Node MTA · Full Pool Governance",
                Limitations = "Scope depends on MTA platform and agreed admin permissions.",
                IncludedFeatures = []
            }
        ]
    };
}

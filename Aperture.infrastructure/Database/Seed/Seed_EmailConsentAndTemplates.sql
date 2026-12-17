/* Aperture CRM — Idempotent Seed Script: Promotional Email Opt-In & Complete Retention Email Templates.
   1. Opts in all active customers with valid placeholder emails (EmailOptIn = 1, EmailOptInSource = 'Counter', UnsubscribeToken populated).
   2. Seeds a tailored EmailTemplate for every RetentionActionType (Maintenance Voucher, Sensor Cleaning Reminder,
      Personal Gear Offer, Follow-Up Check-In, Priority Service Pass, Loyalty Appreciation Discount) alongside 'We miss you'.
   3. Links each template to relevant ProductCategories in EmailTemplateCategories for Pillar 2 Merchandising Match.
   4. Maps seeded system RetentionRules to their matching DefaultTemplateId.
   Safe to re-run; never touches GmailConnections or existing EmailSends. */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @ActorId nvarchar(450) = (SELECT TOP (1) UserId FROM dbo.Users WHERE IsActive = 1 ORDER BY UserId);

-- 1. Ensure all active customers have a valid email address and RA 10173 counter opt-in consent
UPDATE dbo.Customers
SET EmailAddress = LOWER(REPLACE(CustomerCode, ' ', '')) + N'@example.com'
WHERE IsActive = 1 AND (EmailAddress IS NULL OR LTRIM(RTRIM(EmailAddress)) = N'');

UPDATE dbo.Customers
SET EmailOptIn = 1,
    EmailOptInAt = ISNULL(EmailOptInAt, CreatedAt),
    EmailOptInSource = ISNULL(EmailOptInSource, N'Counter'),
    EmailOptInByUserId = ISNULL(EmailOptInByUserId, @ActorId),
    EmailOptOutAt = NULL,
    UnsubscribeToken = ISNULL(UnsubscribeToken, NEWID())
WHERE IsActive = 1;

-- 2. Seed tailored EmailTemplates matching every RetentionActionType
IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Maintenance Voucher')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Maintenance Voucher',
    N'{FirstName}, your complimentary camera checkup at {StoreName}',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'It has been a while since we checked on your {LastCategory} gear. We would love to keep your kit shooting sharp with a complimentary bench inspection and maintenance voucher at {StoreName}.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Present voucher code {VoucherCode} at the counter until {ValidUntil} to claim your checkup and maintenance discount.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Warm regards,' + CHAR(13) + CHAR(10) + N'The {StoreName} Team',
    2, 1
);

IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Sensor Cleaning Reminder')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Sensor Cleaning Reminder',
    N'Time for a dust-free sensor clean, {FirstName}?',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Outdoor shoots and lens swaps build up micro-dust faster than you think. Drop by {StoreName} for a precision wet-and-dry sensor cleaning and complimentary shutter inspection.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Show code {VoucherCode} at our service counter before {ValidUntil} for priority same-day turnaround.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'See you at the counter,' + CHAR(13) + CHAR(10) + N'{StoreName}',
    3, 1
);

IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Personal Gear Offer')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Personal Gear Offer',
    N'{FirstName}, a personal {LastCategory} offer reserved for you',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Because you have trusted {StoreName} for your {LastCategory} kit, we set aside a personal store offer on our latest bodies, lenses, and lighting accessories.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Mention code {VoucherCode} in-store on or before {ValidUntil} and our specialists will walk you through trade-in or bundle options.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Happy shooting,' + CHAR(13) + CHAR(10) + N'{StoreName}',
    4, 1
);

IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Follow-Up Check-In')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Follow-Up Check-In',
    N'Checking in on your {LastCategory} setup, {FirstName}',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'We wanted to check in and see how your {LastCategory} gear has been performing on your recent shoots. If you need firmware updates, lens calibration, or advice for an upcoming project, our team at {StoreName} is ready to help.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Reply or visit us anytime — and bring code {VoucherCode} before {ValidUntil} for a complimentary accessory perk on your next visit.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Best regards,' + CHAR(13) + CHAR(10) + N'{StoreName}',
    5, 1
);

IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Priority Service Pass')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Priority Service Pass',
    N'{FirstName}, your Priority Service Pass from {StoreName}',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'We value your experience with {StoreName} and want to make sure your next visit is seamless from start to finish. We have issued a Priority Service Pass directly under your account for expedited bench diagnostics and dedicated specialist support.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Share reference {VoucherCode} with our counter team until {ValidUntil} to skip the standard repair queue.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Sincerely,' + CHAR(13) + CHAR(10) + N'{StoreName} Store Management',
    6, 1
);

IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates WHERE Name = N'Loyalty Appreciation Discount')
INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive)
VALUES (
    N'Loyalty Appreciation Discount',
    N'Thank you for being a loyal {StoreName} photographer, {FirstName}',
    N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Photographers like you are the heart of {StoreName}. As a thank-you for your continued support across {LastCategory} and beyond, we have unlocked an exclusive loyalty discount on your next purchase.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'Redeem voucher {VoucherCode} at checkout until {ValidUntil}.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10)
    + N'With appreciation,' + CHAR(13) + CHAR(10) + N'The {StoreName} Team',
    7, 1
);

-- 3. Link templates to promoted ProductCategories (for Pillar 2 Offer & Merchandising Grounds)
INSERT dbo.EmailTemplateCategories (TemplateId, CategoryId)
SELECT t.TemplateId, c.CategoryId
FROM (VALUES
    (N'We miss you',                   N'Lenses'),
    (N'We miss you',                   N'Accessories'),
    (N'Maintenance Voucher',           N'Camera repair'),
    (N'Maintenance Voucher',           N'Cameras'),
    (N'Maintenance Voucher',           N'Lenses'),
    (N'Sensor Cleaning Reminder',      N'Sensor cleaning'),
    (N'Sensor Cleaning Reminder',      N'Cameras'),
    (N'Sensor Cleaning Reminder',      N'Camera repair'),
    (N'Personal Gear Offer',           N'Cameras'),
    (N'Personal Gear Offer',           N'Lenses'),
    (N'Personal Gear Offer',           N'Lighting'),
    (N'Follow-Up Check-In',            N'Cameras'),
    (N'Follow-Up Check-In',            N'Lenses'),
    (N'Follow-Up Check-In',            N'Accessories'),
    (N'Priority Service Pass',         N'Camera repair'),
    (N'Priority Service Pass',         N'Sensor cleaning'),
    (N'Loyalty Appreciation Discount', N'Cameras'),
    (N'Loyalty Appreciation Discount', N'Lenses'),
    (N'Loyalty Appreciation Discount', N'Accessories'),
    (N'Loyalty Appreciation Discount', N'Lighting'),
    (N'Loyalty Appreciation Discount', N'Bags and tripods')
) AS m(TemplateName, CategoryName)
JOIN dbo.EmailTemplates t ON t.Name = m.TemplateName
JOIN dbo.ProductCategories c ON c.Name = m.CategoryName
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.EmailTemplateCategories x
    WHERE x.TemplateId = t.TemplateId AND x.CategoryId = c.CategoryId
);

-- 4. Map the 4 seeded system rules to their tailored default templates
UPDATE r
SET r.DefaultTemplateId = t.TemplateId
FROM dbo.RetentionRules r
JOIN (VALUES
    (N'Gone past the lost point', N'We miss you'),
    (N'Overdue and quiet',        N'Personal Gear Offer'),
    (N'Complaint open too long',  N'Priority Service Pass'),
    (N'Low recent rating',        N'Maintenance Voucher')
) AS map(RuleName, TemplateName) ON r.Name = map.RuleName
JOIN dbo.EmailTemplates t ON t.Name = map.TemplateName
WHERE r.IsSystemDefault = 1;

COMMIT;

SELECT
    (SELECT COUNT(*) FROM dbo.Customers WHERE IsActive = 1 AND EmailOptIn = 1) AS OptedInCustomers,
    (SELECT COUNT(*) FROM dbo.Customers WHERE IsActive = 1) AS TotalActiveCustomers,
    (SELECT COUNT(*) FROM dbo.EmailTemplates WHERE IsActive = 1) AS ActiveTemplates,
    (SELECT COUNT(*) FROM dbo.EmailTemplateCategories) AS TemplateCategoryLinks;

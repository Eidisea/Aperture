# Step D: Are the input fields justified?

Aperture CRM, audited 2026-12-06. Read-only: code and documents were read; nothing was built, run or queried. Every input on every screen, panel and dialog is in `D-field-matrix.csv` (135 rows). This file lists the problems found, explains the Blockers and Majors, and summarises the matrix.

**Path key.** The CSV and this file cite file names, which are unique under APP (`03 Source Code\Aperture CRM`).

- Client forms: `Aperture\Forms\Panels\`, `Aperture\Forms\Dialogs\`, `Aperture\Forms\Views\`, `Aperture\Forms\Base\`, plus `Aperture\Forms\LoginForm.cs` and `Aperture\Forms\MainShellForm.cs`.
- Client core: `Aperture\Core\Api\CrmDtos.cs`, `Aperture\Core\Api\ApiClient.cs`, `Aperture\Core\Offline\Offline.cs` and `Aperture\Core\Ui\Lookups.cs`. "client Program.cs" means `Aperture\Program.cs`.
- API: `Aperture.api\Endpoints\Tenant\*.cs`, `Aperture.api\Auth\AuthEndpoints.cs`, `Aperture.api\Auth\UsernameRules.cs` and `Aperture.api\Reports\*.cs`. "api Program.cs" means `Aperture.api\Program.cs`.
- Domain: `Aperture.domain\entities\*.cs`.
- Database:
  - `Aperture.infrastructure\data\TenantCrmDbContext.cs`
  - `Aperture.infrastructure\data\MasterCrmDbContext.cs`
  - `Aperture.infrastructure\identity\ApplicationUser.cs`
  - `Aperture.infrastructure\Migrations\TenantCrmDb\`, which holds `TenantCrmDbContextModelSnapshot.cs` and the dated migrations.
- Documents in `01 Documentation`:
  - `Aperture CRM - Forms and Fields Plan.md`
  - `Aperture CRM - Lab 2 Build Plan.md`
  - `LAB-REQUIREMENTS.md`
  - `Aperture CRM - Revisions After Lab 2.md`
- Documents in APP: `handoff.md`, `prompts\01-audit-prompt.md` and `ui-check\phase-9\phase9-checks.txt`.

## Findings

Ordered by severity. IDs: FLD = fields, DATA = data integrity, SEC = security or validation holes.

| ID | Severity | Area | Finding | Evidence | Why it matters here | Fix direction | Done when | Effort | Prof requirement touched |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| FLD-01 | Blocker | + Add contact (NewContactBox) | The short + Add contact box cannot save on a store that has an active Required custom field. It sends `fieldValues: {}`. The API treats an empty object as values that were given and answers "Enter Camera system." with no field key. | CrmDtos.cs:147; NewContactBox.cs:58, :61; ApiClient.cs:23-28; CustomerEndpoints.cs:352-357, :291; SyncEndpoints.cs:77-81; handoff.md:206; phase9-checks.txt:39 | On tenant B, a new walk-in cannot be added from Record sale or Log interaction. Offline, the contact and the sale or interaction made for it both land in Sync issues. The Phase 9 done-when cannot be shown. | Send `FieldValues = null` from the short box: make the DTO default null and let the Contact panel set it. Or skip the Required check on create when the dictionary is empty. | On tenant B, + Add contact inside Record sale saves online and offline, sync accepts it, the customer panel shows "Missing: Camera system", and Details missing lists the contact. | S | Lab 2 Phase 9 (Lab 2 Build Plan.md:73-77, :88); Forms and Fields Plan.md:150; L1-R7; Revisions R1 (Add contact offline) |
| DATA-01 | Blocker | Database | A `Suppliers` table (code, name, contact person, number, email, address) is created in every tenant database, and nothing uses it. | Supplier.cs:3-19; TenantCrmDbContext.cs:18; 20261118224452_AddSuppliersToTenantCrm.cs:15-21; TenantCrmDbContextModelSnapshot.cs:1093-1129 | The CRM-not-ERP check is "show the table list", and supplier tables are not allowed. The check fails on sight. | Add a migration that drops `Suppliers`, then delete the entity and the DbSet. | The tenant table list and the model snapshot have no Suppliers. | S | CRM, not ERP (LAB-REQUIREMENTS.md:288) |
| FLD-02 | Major | Contact panel / Customers | The planned Gmail retention promos have nothing to stand on: no email-marketing consent, consent date, consent source, unsubscribe date or unsubscribe token. | Customer.cs:12-26; TenantCrmDbContextModelSnapshot.cs:232-288; CustomerEndpoints.cs:83; CustomerPanel.cs:82; 01-audit-prompt.md:60 | Promos would go to every stored address. RA 10173 needs evidenced consent and lets the customer object to direct marketing. | Add EmailOptIn, EmailOptInAt, EmailOptInSource, EmailOptInBy, EmailOptOutAt and UnsubscribeToken; EmailBouncedAt is optional. Put a checkbox in the Contact panel that is never pre-ticked and works only when Email is filled. Carry it in the offline payload. Filter promo recipients on it. | A contact shows consent with its date and source. The recipient query excludes customers without consent and those who unsubscribed. The unsubscribe link sets EmailOptOutAt. | M | Planned Gmail promos (01-audit-prompt.md:60); Revisions R1 offline payload |
| FLD-03 | Major | Contact panel, Store settings, CustomFieldPanel, User panel | Some errors that belong to one field show in the panel footer or a form message line, not under the field. Cases: custom-field values, Lost after at or below Overdue after, a custom-field type change, and usernames that Identity refuses. | CustomerEndpoints.cs:241, :291; ContactPanel.cs:140-147, :260-268; SidePanelBase.cs:190-199, :274-283; StoreSettingsView.cs:54, :137; SettingsEndpoints.cs:47-48; StoreListEndpoints.cs:138-139; CustomFieldPanel.cs:34-35, :77-78; UserEndpoints.cs:71-72 | The professor's rule is red text under the field. Number custom fields have no client check, so "abc" is caught only by the API and shown in the footer. | Return field keys (fieldValues.{id}, fieldType, username) and map them in the client. Pre-check in the client: MaxLength 200 and a number parse. Set the Lost minimum to Overdue + 0.1. Lock the Type chips in edit mode. | Each case shows red text under its own control, and the footer stays empty. | M | No message boxes; errors in red under the field |
| DATA-02 | Major | Database / Customers | The Customers table has no lengths, a nullable mobile and no unique keys. Name, mobile, email, address and code are nvarchar(max). ContactNumber allows NULL. There is no unique index on the mobile or on CustomerCode. The duplicate and next-code checks run in a default (read-committed) transaction. | TenantCrmDbContextModelSnapshot.cs:240-266, :280-285; 20261118222428_AddCustomersToTenantCrm.cs:20-23; TenantCrmDbContext.cs:93-98; CustomerEndpoints.cs:238, :287, :330-349 | Every KPI starts from this table, yet only app code protects it. Two counters, or two offline PCs syncing, can create the same mobile or the same CUST code. nvarchar(max) cannot be indexed for search. | One migration: CustomerName nvarchar(200) NOT NULL, ContactNumber nvarchar(13) NOT NULL in one normalized form, EmailAddress nvarchar(256), CustomerCode nvarchar(20) with a unique index, and a unique index on the normalized mobile. Check existing rows for duplicates first. | The snapshot shows the lengths and indexes. A duplicate mobile or code inserted with SQL fails. | M | L1-R1; Revisions R1 sync |
| DATA-03 | Major | Contact panel / search | Mobile numbers are saved as typed and searched with Contains on that text, so 09175550142 does not find 0917 555 0142. +63 numbers are refused, although the duplicate key already understands the 63 prefix. | ContactPanel.cs:226-228; ContactPanel.Designer.cs:72; NewContactBox.cs:49, :58; CustomerEndpoints.cs:82, :234, :278, :301-306, :320-323; RiskEndpoints.cs:35-36; StockEndpoints.cs:108-109 | Asking for the mobile number is the main look-up at the counter. A miss sends staff to Add contact, where the duplicate block then stops them. | Save one normalized form (09XXXXXXXXX or +639XXXXXXXXX) and format it for display. In search, strip non-digits from the term and compare digits. Accept +63 and 63 and convert them. | 09175550142, 0917 555 0142 and +63 917 555 0142 find the same customer in the Customers, At risk and waitlist searches. | M | L1-R1; Revisions R1 (offline look-up) |
| SEC-01 | Major | Record sale | A service line with quantity above 32,767 crashes the save. int.TryParse passes, then short.Parse throws OverflowException. Only ApiException is caught and there is no global handler, so WinForms shows its own error dialog. | RecordSalePanel.cs:138, :176-183, :260, :271; SidePanelBase.cs:274-283; TenantCrmDbContextModelSnapshot.cs:725-726; client Program.cs has no ThreadException handler | A typo such as 50000 on Sensor cleaning pops a .NET dialog in front of the professor and loses the sale being typed. | Make quantity a 1 to 999 stepper, or use short.TryParse with the error under Qty. Add an Application.ThreadException handler that writes to the footer. | Typing 40000 on a service line shows a red error under Qty and no dialog. | S | No message boxes; Revisions R1 (Record sale offline) |
| SEC-02 | Major | User panel / Add user | Usernames with ñ fail. The suggestion keeps ñ, the API accepts any Unicode letter, and Identity refuses it. That refusal has no field key. | UsernameRules.cs:20-26; UserEndpoints.cs:46-48, :71-72; api Program.cs:36 | ñ is common in Filipino names (Peña, Niño), so adding such a staff member fails with a footer message. | Fold accents in the suggestion (ñ to n). Validate against the Identity character set with field key username. | Add user "Niña Peña" suggests nina.pena and saves. Typing peña shows a red error under Username. | S | Errors under the field; Users (Forms and Fields Plan.md:209-219) |
| FLD-04 | Minor | Contact panel | Customers.Address is stored and accepted by the API, but it has no input and is never shown. | Customer.cs:20; CustomerEndpoints.cs:12, :280, :399; ContactPanel.cs:240; CustomerPanel.cs:82; Forms and Fields Plan.md:142-148 | It is unused personal data. RA 10173 Sec. 11 asks for data that is adequate and not excessive. | Drop the column and the record field. | Address is gone from the entity, the API record and the snapshot. | S | Plan fidelity |
| FLD-05 | Minor | Main shell (sidebar) | The sidebar box is labelled Search but searches only Customers. | MainShellForm.Designer.cs:180; MainShellForm.cs:369-380 | Staff will type an OR number there and get nothing. | Label it "Search customers", or add OR number and item results. | An OR number typed there finds the sale, or the label says it searches customers. | S | none |
| FLD-06 | Minor | Void sale dialog | The void reason is free text, so voids cannot be counted by cause. | VoidSaleDialog.Designer.cs:27-28; SalesEndpoints.cs:102-104; Purchase.cs:38 | A manager cannot tell typos from returns or duplicates. | Use chips (Wrong item, Wrong amount, Customer returned it, Duplicate entry, Other) plus an optional note. | The dialog shows chips and VoidReason holds one of them. | S | L1-R5 (append-only with voiding) |
| FLD-07 | Minor | Log interaction | Inquiry Channel is collected, but no KPI, graph, report or risk rule reads it. It is only shown on the inquiry panel. | InteractionPanel.cs:91; OperationalReport.cs:36-53; BiEndpoints.cs:133-282 | L1-R2 requires the field, so it should earn its place. | Add inquiries by channel to the Operational report. | The PDF shows inquiry counts per channel. | S | L1-R2; L1-R6 |
| FLD-08 | Minor | Record sale | Product lines have no serial number (optional Add). | Purchase.cs:20-38; RecordSalePanel.cs:130-153 | Camera bodies and lenses carry serials, and warranty and defect complaints need them. | Add an optional Purchases.SerialNo nvarchar(40), shown only for product lines. | A sale line can hold a serial, and Sales search finds it. | M | none (after-sales; not an ERP field) |
| FLD-09 | Minor | Interaction panel | Mark converted has no link to the sale (optional Add). | InteractionPanel.cs:144-147; BiEndpoints.cs:149; SalesEndpoints.cs:305 | The Inquiry conversion KPI counts a status set by hand, and R3 asks where each number comes from. | Add an optional Inquiries.ConvertedReceiptNo, picked when marking Converted. | The drill-down shows the receipt behind each conversion. | M | Revisions R3; L2-R1 |
| FLD-10 | Minor | + Add contact (NewContactBox) | The short box has no live duplicate notice. The 409 appears only after Save. | NewContactBox.cs:48-54, :71-72; ContactPanel.cs:181-199 | At the counter, staff should pick the existing customer, not retype them. | Reuse the Contact panel's live check. | A known number typed in the short box shows "This number belongs to ..." before Save. | S | Forms and Fields Plan.md:145 |
| DATA-04 | Minor | Record sale | Neither client nor API sets a lower bound on the sale date or an upper bound on the line amount. | RecordSalePanel.cs:64, :188-192, :262; SalesEndpoints.cs:205-206, :213; TenantCrmDbContext.cs:252 | A wrong year or an extra zero changes usual time, lifetime value, the segment and G6. Past decimal(12,2), the save fails with a server error. | Add a lower bound (for example 1 year back) and a sanity cap, both shown under the field. | Both limits show red text under the field. | S | L2-R5 (risk rule inputs) |
| DATA-05 | Minor | Complaints | The entity defaults priority to Low, while the plan and the client use Medium. | Complaint.cs:19; LogInteractionPanel.cs:72, :206; Forms and Fields Plan.md:186 | Any insert path that leaves priority out stores Low. | Default the entity to Medium. | Complaint.cs defaults to Medium. | S | L1-R3 |
| DATA-06 | Minor | Add item / Record sale | Item names may have 200 characters, but sales keep only the first 100. | AddItemPanel.Designer.cs:39; StockEndpoints.cs:229-230; TenantCrmDbContextModelSnapshot.cs:603-606; SalesEndpoints.cs:262; 20261122020909_ProceduresUseAppTime.cs:27 | Receipts and reports show a cut name with no warning. | Limit item names to 100 in client and API, or widen Purchases.ItemName to 200. | One length in every place. | S | L1-R5 |
| DATA-07 | Minor | Dashboard insight | The G3 suggestion looks for the complaint type literally named "Delay". | BiInsights.cs:98-99; StoreListEndpoints.cs:70-97 | Renaming the type in Store settings silently drops the suggestion. | Base the suggestion on whichever type is top, or on a flag on the type. | Renaming Delay keeps a sensible suggestion. | S | L2-R2; Revisions R3 |
| DATA-08 | Minor | Contact panel | Number custom-field values are saved as typed, so 1,000 and 1000 both pass. | StoreListEndpoints.cs:186-188; ContactPanel.cs:140-147 | Search, and any later use, see two spellings of one value. | Save an invariant number string. | Saving 1,000 stores 1000. | S | L1-R7 (searchable custom fields) |
| SEC-03 | Minor | API | Some length and range checks exist only in the client: inquiry status notes, custom-field choices, customer email, counted stock and starting stock. | InteractionEndpoints.cs:265; TenantCrmDbContext.cs:140, :214; StoreListEndpoints.cs:171-176; CustomerEndpoints.cs:324-325; StockEndpoints.cs:142, :232 | A crafted request gets a server error from SQL truncation, or stores an out-of-range value. | Mirror the client limits in the API, with field keys. | Each limit returns a keyed 400. | S | none |
| SEC-04 | Minor | Change password dialog | The new password may equal the current one, so a user can keep the temporary password the admin saw. | AuthEndpoints.cs:97; ChangePasswordDialog.cs:38-40; UserPanel.cs:140-148 | The forced change at first sign-in can be skipped in effect. | Refuse new = current with field key newPassword. | Re-entering the temporary password shows a red error under New password. | S | none |
| SEC-05 | Minor | Contact panel | Any signed-in role can deactivate or reactivate a customer. | CustomerEndpoints.cs:248-262; ContactPanel.cs:292-306; Forms and Fields Plan.md:150 | Deactivating hides a customer from lists and from the risk view. Other store-wide changes are Manager-only (StockEndpoints.cs:227). | Decide: make it Manager-only, or keep it open and say so in the plan. | The rule is written down and enforced in the API. | S | none |

## Detail: Blockers and Majors

**FLD-01 (Blocker): + Add contact fails on stores with a Required custom field.**
- How it fails:
  - The short box builds a `CustomerSave` with only the name and mobile (NewContactBox.cs:58).
  - The DTO starts `FieldValues` as a new, empty dictionary (CrmDtos.cs:147), and the JSON settings include it (ApiClient.cs:23-28). So the request carries `"fieldValues": {}`.
  - `SaveFieldValuesAsync` returns early only for null. An empty dictionary goes on to the Required-field loop, and the API answers "Enter Camera system." as a plain 400 with no field key (CustomerEndpoints.cs:352-357, :291).
  - Tenant B is seeded with exactly that field (handoff.md:206). On tenant B, a new walk-in cannot be added from Record sale or Log interaction.
- Offline it is worse:
  - The contact is queued (NewContactBox.cs:61) and refused at sync.
  - The sale or interaction made for that contact is refused too, because its contact never uploaded (SyncEndpoints.cs:77-81).
  - Nothing is lost: Sync issues keeps both, and Fix opens the full Contact panel (SyncIssuesPanel.cs:96-104).
- What breaks:
  - The plan says this exact path must save and show Missing (Forms and Fields Plan.md:150).
  - The Lab 2 Phase 9 done-when cannot be shown (Lab 2 Build Plan.md:88).
- Why the test missed it: the Phase 9 check that passed (phase9-checks.txt:39) was an API-only call that sent no fieldValues, so it did not reproduce the client.
- Fix: send null from the short box, or treat an empty dictionary as null on create.

**DATA-01 (Blocker): a Suppliers table in every tenant database.**
- What is there:
  - Supplier.cs:3-19 defines SupplierCode, SupplierName, ContactPerson, ContactNumber, EmailAddress, Address and IsActive.
  - TenantCrmDbContext.cs:18 maps it. Migration 20261118224452_AddSuppliersToTenantCrm.cs:15-21 creates it, and the snapshot still has it (TenantCrmDbContextModelSnapshot.cs:1093-1129).
  - No endpoint or screen uses it. Only comments mention suppliers (StockView.cs:19; StockEndpoints.cs:37).
- Why it is a Blocker: the requirements check CRM-not-ERP by showing the table list, with no supplier tables allowed (LAB-REQUIREMENTS.md:288). Anyone who opens the table list sees dbo.Suppliers.
- Fix: drop it in a migration and remove the entity and the DbSet.
- Out of scope here: Product.UnitPrice and Inventory.ReorderLevel stay in the database by decision. They are not exposed by any endpoint or screen (checked: StockEndpoints.cs:51, StockView.cs:19).

**FLD-02 (Major): no consent data for the planned Gmail promos.**
- The gap:
  - Customer holds name, mobile, email, address, code, active flag, created date and branch, and nothing about marketing consent (Customer.cs:12-26).
  - Only search and the customer panel read the email (CustomerEndpoints.cs:83; CustomerPanel.cs:82).
  - If promos go out through the Gmail API as things stand, every customer with an address gets mail. There is no record that they agreed and no way for them to stop it.
- The law:
  - RA 10173 defines consent as freely given, specific and informed, and evidenced by written, electronic or recorded means (Sec. 3(b)).
  - Its IRR gives the right to object to processing for direct marketing (Sec. 34).
- What others keep:
  - Shopify keeps a per-customer email-marketing consent with a state, an opt-in level and a consent date.
  - Square marks email_unsubscribed.
  - Zoho CRM has an Email Opt Out checkbox that its unsubscribe links tick.
- Fix:
  - Add the Add rows in the matrix.
  - Put a checkbox in the Contact panel that is never pre-ticked and works only when Email is filled.
  - Carry consent in the offline payload so offline Add contact keeps it.
  - Make the promo recipient query filter on EmailOptIn = 1 and EmailOptOutAt IS NULL.
  - Leave the short + Add contact box as it is (Lab 2 Build Plan.md:77). Consent is asked in the full panel.

**FLD-03 (Major): field errors that land in the footer or a message line.**
The professor's rule is red text under the field. Four input paths break it:
- **Custom-field values.**
  - The API returns these errors without a field key (CustomerEndpoints.cs:241, :291).
  - ContactPanel maps only name, mobile and email (ContactPanel.cs:260-268), so SidePanelBase shows the message in the footer (SidePanelBase.cs:190-199, :274-283).
  - Number fields have no client check (ContactPanel.cs:140-147), so "abc" becomes a footer error.
- **Lost after at or below Overdue after.**
  - The API already sends the key lostMultiplier (SettingsEndpoints.cs:47-48).
  - Store settings shows every error in one message line (StoreSettingsView.cs:54, :137).
- **Changing a custom field's type.**
  - The chips stay enabled in edit mode (CustomFieldPanel.cs:34-35).
  - The API refuses the change without a key (StoreListEndpoints.cs:138-139).
  - The panel maps only two messages, by their text (CustomFieldPanel.cs:77-78).
- **Usernames that Identity refuses** (UserEndpoints.cs:71-72; see SEC-02).
- Fix:
  - Return field keys and map them in the client.
  - Pre-check in the client: MaxLength 200, a number parse, and a Lost minimum of Overdue + 0.1.
  - Lock the Type chips in edit mode.

**DATA-02 (Major): the Customers table is unconstrained.**
- Column types:
  - CustomerName, ContactNumber, EmailAddress, Address and CustomerCode are nvarchar(max) (TenantCrmDbContextModelSnapshot.cs:240-266).
  - They were created that way (20261118222428_AddCustomersToTenantCrm.cs:20-23) and never configured afterwards (TenantCrmDbContext.cs:93-98).
- Nullability: ContactNumber allows NULL, although the client and the API require it.
- Indexes: the only ones are on BranchId and ClientRowId (snapshot :280-285). Nothing stops two rows with the same mobile or the same CustomerCode.
- Concurrency: the app checks duplicates (CustomerEndpoints.cs:330-342) and picks the next code (:344-349) inside a default read-committed transaction (:238, :287). Two counters, or two offline PCs syncing, can both pass the check.
- Contrast: Inquiries, Complaints and Purchases all have lengths and checks (TenantCrmDbContext.cs:157-272). Customers is the exception, and every KPI starts from it.
- Fix: one migration with lengths that match the client and the API, NOT NULL on the mobile, and unique indexes on the normalized mobile and on CustomerCode. Run a duplicate check on existing rows first.

**DATA-03 (Major): mobile numbers are stored as typed.**
- Saving:
  - Both forms accept spaces and dashes and check only the digits (ContactPanel.cs:226-228; NewContactBox.cs:49).
  - The text is then saved as typed (CustomerEndpoints.cs:234, :278). The placeholder itself shows spaces (ContactPanel.Designer.cs:72).
- Searching: text is compared with Contains in Customers (CustomerEndpoints.cs:82), At risk (RiskEndpoints.cs:35-36) and the waitlist (StockEndpoints.cs:108-109). A number saved as 0917 555 0142 is not found by 09175550142, and the other way round.
- Normalizing: only the duplicate check normalizes, using the last 10 digits (CustomerEndpoints.cs:301-306). That key already handles a 63 prefix, while Validate refuses +63 numbers (:322-323).
- Effect: staff who cannot find a customer try to add them and hit the duplicate block.
- Fix:
  - Store one normalized form and format it for display.
  - Compare digits in search.
  - Accept +63 and 63 input and convert them.
  - Migrate existing rows once.

**SEC-01 (Major): quantity overflow crashes Record sale.**
- The path:
  - Quantity is a free TextBox (RecordSalePanel.cs:138). The check is int.TryParse and at least 1 (:260).
  - The stock check is skipped for services (:176-183). The body then uses short.Parse (:271).
  - A service line with 32768 or more throws OverflowException.
- Why it shows a dialog: SidePanelBase catches only ApiException (SidePanelBase.cs:274-283), and the client has no Application.ThreadException handler. WinForms shows its own unhandled-exception dialog, a message box the professor bans, and the sale is not saved.
- The column is smallint (TenantCrmDbContextModelSnapshot.cs:725-726).
- Fix:
  - Make quantity a 1 to 999 stepper, or use short.TryParse with a red error under Qty.
  - Add a global handler that writes to the footer.

**SEC-02 (Major): usernames with ñ fail.**
- The path:
  - UsernameRules.FromFullName keeps every char.IsLetterOrDigit (UsernameRules.cs:20-26), so "Niña Peña" becomes niña.peña.
  - The API check also allows any Unicode letter (UserEndpoints.cs:46-48).
  - Identity allows only a-z, 0-9 and - . _ @ (api Program.cs:36), so CreateAsync refuses the name.
  - The refusal comes back without a field key (UserEndpoints.cs:71-72) and shows in the footer.
- Why it matters: ñ is common in Filipino names, so this is a likely failure when adding a user during a demo.
- Fix: fold accents in the suggestion and check the Identity character set in Validate, with field key username.

## Summary

### Rows and verdicts

- 135 rows, not counting the header. They cover every input on the listed screens, panels and dialogs, every search box and filter, and the buttons that write data. They also include 12 Add rows and 1 database-only row.
- Keep 104, Change 17, Remove 2, Add 12.
- The 12 Adds split into 8 to build or consider now and 4 deferred by design:
  - Now: 6 consent rows, the serial number and the converted-on-sale link.
  - Deferred to Premium and the Final Lab: Home branch, user Branch, Reports Branch and the Dashboard branch filter.
- Findings: 23 in all. Blocker 2 (FLD-01, DATA-01), Major 6 (FLD-02, FLD-03, DATA-02, DATA-03, SEC-01, SEC-02), Minor 15.

### Rows per screen

| Screen | Rows | Keep | Change | Remove | Add |
| --- | --- | --- | --- | --- | --- |
| Sign in | 2 | 2 | 0 | 0 | 0 |
| Change password dialog | 3 | 2 | 1 | 0 | 0 |
| Main shell (sidebar) | 1 | 0 | 1 | 0 | 0 |
| Home | 1 | 1 | 0 | 0 | 0 |
| Follow-ups | 1 | 1 | 0 | 0 | 0 |
| Customers list | 4 | 3 | 1 | 0 | 0 |
| Contact panel (Add/Edit contact) | 16 | 3 | 5 | 1 | 7 |
| + Add contact (NewContactBox) | 3 | 1 | 2 | 0 | 0 |
| Customer panel | 2 | 2 | 0 | 0 | 0 |
| Record sale | 10 | 6 | 3 | 0 | 1 |
| Sales list | 4 | 4 | 0 | 0 | 0 |
| Sale panel | 1 | 1 | 0 | 0 | 0 |
| Void sale dialog | 1 | 0 | 1 | 0 | 0 |
| Log interaction (Inquiry, Complaint, Feedback) | 13 | 13 | 0 | 0 | 0 |
| Interactions list | 5 | 5 | 0 | 0 | 0 |
| Interaction panel | 3 | 2 | 0 | 0 | 1 |
| Stock list | 2 | 2 | 0 | 0 | 0 |
| Item panel | 2 | 2 | 0 | 0 | 0 |
| Count stock dialog | 2 | 2 | 0 | 0 | 0 |
| Add item panel | 3 | 3 | 0 | 0 | 0 |
| Users list | 2 | 2 | 0 | 0 | 0 |
| User panel / Add user | 6 | 4 | 1 | 0 | 1 |
| Store settings (lists) | 2 | 2 | 0 | 0 | 0 |
| ListItemDialog | 4 | 4 | 0 | 0 | 0 |
| CustomFieldPanel | 4 | 3 | 1 | 0 | 0 |
| Store settings (Thresholds, incl. at-risk) | 12 | 11 | 1 | 0 | 0 |
| Reports | 4 | 3 | 0 | 0 | 1 |
| Dashboard | 3 | 2 | 0 | 0 | 1 |
| Retention: At risk list | 2 | 2 | 0 | 0 | 0 |
| Retention: Actions list | 3 | 3 | 0 | 0 | 0 |
| Log action panel | 7 | 7 | 0 | 0 | 0 |
| Action panel | 2 | 2 | 0 | 0 | 0 |
| Sync issues panel | 2 | 2 | 0 | 0 | 0 |
| Graph detail panel | 2 | 2 | 0 | 0 | 0 |
| Database only (no screen) | 1 | 0 | 0 | 1 | 0 |
| **Total** | **135** | **104** | **17** | **2** | **12** |

### Client / API / database disagreements

1. **Customers.CustomerName length:** client 200, API 200, database nvarchar(max) (ContactPanel.Designer.cs:48; CustomerEndpoints.cs:319; TenantCrmDbContextModelSnapshot.cs:261-263).
2. **Customers.ContactNumber required flag:** required in client and API; NULL allowed in the database (ContactPanel.cs:227; CustomerEndpoints.cs:321; snapshot :251-252).
3. **Customers.ContactNumber format:**
   - Client: MaxLength 20 and 11 digits starting 09.
   - API: 11 digits.
   - Database: nvarchar(max), saved as typed.
   - Inside the API, the duplicate key accepts a 63 prefix while Validate refuses +63 (CustomerEndpoints.cs:301-306 against :322-323).
4. **Customers.EmailAddress length:** client 256, API none, database nvarchar(max) (ContactPanel.Designer.cs:131; CustomerEndpoints.cs:324-325; snapshot :265-266).
5. **Customers.CustomerCode uniqueness:** the API picks the next code without a lock, and the database has no unique index (CustomerEndpoints.cs:344-349; snapshot :280-285).
6. **Customers.Address:** no client field, the API accepts any length, and the database column is nvarchar(max) (ContactPanel.cs:240; CustomerEndpoints.cs:280; snapshot :240-241).
7. **CustomerFieldValues.Value:** client has no MaxLength and no number check; API allows 200 and parses numbers; database is nvarchar(200) (ContactPanel.cs:140-147; StoreListEndpoints.cs:183-188; TenantCrmDbContext.cs:152).
8. **CustomFields.Choices:** client 400, API no check, database nvarchar(400) (CustomFieldPanel.Designer.cs:102; StoreListEndpoints.cs:171-176; TenantCrmDbContext.cs:140).
9. **StatusChanges.Notes on the inquiry status route:** client 500 (the field is hidden for inquiries), API no check, database nvarchar(500) (InteractionPanel.Designer.cs:126; InteractionEndpoints.cs:265; TenantCrmDbContext.cs:214).
10. **Purchases.Quantity:** client accepts any whole number of at least 1 and then calls short.Parse; API needs more than 0; database is smallint (RecordSalePanel.cs:260, :271; SalesEndpoints.cs:212; snapshot :725-726).
11. **Purchases.Amount:** client and API need more than 0 with no maximum; database is decimal(12,2) (RecordSalePanel.cs:262; SalesEndpoints.cs:213; TenantCrmDbContext.cs:252).
12. **Item name:** Products.ProductName is 200 in client, API and database, but Purchases.ItemName keeps 100 (AddItemPanel.Designer.cs:39; snapshot :603-606; SalesEndpoints.cs:262).
13. **Complaints.Priority default:** Medium in the client and plan, Low in the entity (LogInteractionPanel.cs:72; Complaint.cs:19).
14. **Stock counts:** client 0 to 100,000; API at least 0 with no maximum; database at least 0 (CountStockDialog.Designer.cs:61; AddItemPanel.Designer.cs:101; StockEndpoints.cs:142, :232; TenantCrmDbContext.cs:229).
15. **Lost above Overdue:** no client rule; API and database enforce it (StoreSettingsView.Designer.cs:380-384; SettingsEndpoints.cs:47-48; TenantCrmDbContext.cs:295-304).
16. **Username characters:**
    - Client: length only.
    - API: any Unicode letter or digit, plus . - _
    - Identity: a-z 0-9 - . _ @
    - Evidence: UserPanel.Designer.cs:108; UserEndpoints.cs:46-48; api Program.cs:36.
17. **New password rules:** the client checks only that the password is present and matches; the API applies the Identity rules (ChangePasswordDialog.cs:38-40; api Program.cs:33).

These agree in all three layers:
- Inquiry subject (150), complaint details (500) and feedback comment (500).
- Void reason (200) and receipt number (30).
- Justification (15 to 500, with a LEN check) and outcome notes (500, required for Lost).
- Category, complaint type, retention action and custom-field label names (60).
- User full name (100) and product name (200).
- All 12 threshold and at-risk ranges.

### Planned but not built

- **Home branch, user Branch, Reports Branch and the Dashboard branch filter** (Forms and Fields Plan.md:147, :216, :205, :233). These are Premium and Final Lab only, by design. The matrix lists them as deferred Adds.
- **Email-marketing consent and unsubscribe** for the planned Gmail promos (FLD-02).

### Built but not in the plan

- **Customers.Address:** in the database and API only (FLD-04, Remove).
- **Suppliers table:** in the database only (DATA-01, Remove).
- **Sales period All time:** an extra option (SalesView.cs:23).
- **Interactions filter chips for period, category and complaint type:** set by the dashboard's Open full list for R3 (InteractionsView.cs:112-118). Kept, because R3 needs them.
- **Customers addedFrom and addedTo API filters:** used only by the Home stat tiles (CustomerEndpoints.cs:73, :78; HomeView.cs:129-130).
- **Customer codes in pickers:** the plan's picker shows name and mobile (Forms and Fields Plan.md:158), but the display adds a [CUST001] code (CrmDtos.cs:100). This is harmless.

### Checked and in order

- **CRM, not ERP:**
  - Product.UnitPrice and Inventory.ReorderLevel are not sent by any endpoint or shown on any screen (StockEndpoints.cs:51; StockView.cs:19).
  - No input asks for supplier, cost, price list, reorder level, purchase order, invoice or ledger data (AddItemPanel.cs:14).
- **Receipt numbers:** unique per store inside a serializable transaction with UPDLOCK and HOLDLOCK (SalesEndpoints.cs:179, :236-246).
- **Plan gating:** Segment, the at-risk settings, retention action types and the BI report are all hidden on Basic (CustomersView.cs:50; StoreSettingsView.cs:26, :69-70; ReportsView.cs:46).
- **Offline:** Add contact, Log interaction and Record sale all post through Offline.PostOrQueueAsync (Offline.cs:127-138). The live duplicate check uses the local copy when offline (ContactPanel.cs:195).
- **The at-risk view and the 7 KPIs and 6 graphs** read only fields that have an input:
  - Purchases, Feedback.Rating, interaction dates, complaint status, RetentionActions outcomes and TenantSettings.
  - None of them reads Channel, Priority, PaymentMethod, Quantity, Comment, Email, Address or custom fields.

### Sources checked on the web

- Shopify Admin GraphQL, email-marketing consent (marketingState, marketingOptInLevel, consentUpdatedAt, sourceLocationId): https://shopify.dev/docs/api/admin-graphql/latest/objects/CustomerEmailMarketingConsentState
- Square Customers API, CustomerPreferences.email_unsubscribed: https://developer.squareup.com/reference/square/objects/CustomerPreferences
- Zoho CRM Contacts standard fields (Email Opt Out): https://www.zoho.com/crm/help/contacts/standard-fields.html
- RepairShopr features (serial numbers on invoices to track warranties): https://www.repairshopr.com/features
- Lightspeed Retail R-Series customer schema, community mirror only (noEmail flag): https://apis.io/schemas/lightspeed-pos/retail-r-series-customer/. This is not an official source, so Lightspeed claims are marked unverified.
- Claims about RA 10173 come from the Act and its IRR as cited. Claims marked "unverified" in the CSV were not confirmed in this audit.

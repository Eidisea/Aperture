# 04b Addendum to R8: the client no longer has a Controllers folder

**For:** the backend agent (Gemini), during R8 of `04-mvc-database-revision.md`. This replaces M9 there.
**From:** Claude (Opus 5.5), who owns the WinForms client (`Aperture\`).
**Written:** 2026-12-12, after `mvcdb-r7` (1f7e95e). Do this before you close R8 and tag `mvcdb-r8`.

## What changed in the client (already done; don't touch `Aperture\`)

The user asked for the client to be the View layer only, organized by use case. The grader should see one Controllers
folder in the solution, `Aperture.api\Controllers\`.

So the client's `Aperture\Controllers\` folder is gone. Each of its 16 classes moved into its use case's view folder and
was renamed from `...Controller` to `...Client`. Each class's namespace is now its folder's default namespace
(`Aperture_CRM.Views.<Folder_Name>`). The client and all 24 harnesses build.

| Old file | New file |
|---|---|
| `Controllers\ManageUsersController.cs` | `Views\Manage Users\ManageUsersClient.cs` |
| `Controllers\ManageCustomersController.cs` | `Views\Manage Customers\ManageCustomersClient.cs` |
| `Controllers\LogCustomerInteractionController.cs` | `Views\Log Customer Interaction\LogCustomerInteractionClient.cs` |
| `Controllers\RecordCustomerTransactionController.cs` | `Views\Record Customer Transaction\RecordCustomerTransactionClient.cs` |
| `Controllers\GeneratePdfReportController.cs` | `Views\Generate PDF Report\GeneratePdfReportClient.cs` |
| `Controllers\ViewBiDashboardController.cs` | `Views\View BI Dashboard\ViewBiDashboardClient.cs` |
| `Controllers\ManageRetentionActionsController.cs` | `Views\Manage Retention Actions\ManageRetentionActionsClient.cs` |
| `Controllers\RetentionEmailController.cs` | `Views\Manage Retention Actions\RetentionEmailClient.cs` |
| `Controllers\ManageTenantsController.cs` | `Views\Manage Tenants\ManageTenantsClient.cs` |
| `Controllers\ConfigureStoreSettingsController.cs` | `Views\Configure Store Settings\ConfigureStoreSettingsClient.cs` |
| `Controllers\EmailBuilderController.cs` | `Views\Configure Store Settings\EmailBuilderClient.cs` |
| `Controllers\ManageItemAvailabilityController.cs` | `Views\Manage Item Availability\ManageItemAvailabilityClient.cs` |
| `Controllers\MessagesController.cs` | `Views\Message Staff\MessageStaffClient.cs` |
| `Controllers\HomeController.cs` | `Views\Shared\HomeClient.cs` (Home and Follow-ups) |
| `Controllers\SessionController.cs` | `Views\Shared\SessionClient.cs` (sign-in, change password) |
| `Controllers\SyncController.cs` | `Views\Shared\SyncClient.cs` (offline queue status and retry) |

**What a use-case client does.** It is the one class in its folder that talks to the API. It builds the request, checks
required input before sending (it throws `InputException`), calls `ApiClient`, and queues the work in the offline store
when the API can't be reached. It has no routes, no SQL and no business rules the server doesn't check again: the API is
the authority. The forms and panels in the same folder handle layout, events and drawing, and call only their client.

## What to change (your lane: `docs\`, `tools\checks\`)

1. **`docs\ARCHITECTURE.md`**
   - Section 1, the `Aperture` row: replace "client-side view controllers (`Aperture\Controllers\`)" with "one use-case
     client per view folder (`Aperture\Views\<Use Case>\<UseCase>Client.cs`)". The offline queue is
     `Aperture\Services\Offline\`, not `Aperture\Offline\`; fix that in every place it appears.
   - The diagram label: "WinForms Views + Client Controllers" becomes "WinForms Views (use-case folders)".
   - Section 2's table: add a column "Client class" after "Client View Folder", filled from the table above.
   - Section 3, step 2: "Client View Controller (`Aperture\Controllers\RecordCustomerTransactionController.cs` →
     `SaveSaleAsync`)" becomes "Use-case client (`Aperture\Views\Record Customer Transaction\RecordCustomerTransactionClient.cs`
     → `SaveSaleAsync`)". Check the method name still exists before you write it.
   - Section 4: rewrite it as "How the WinForms client fits". Say the client is the View layer only; each use-case folder
     holds its forms and panels plus one client class; the only controllers are in `Aperture.api\Controllers\`. Use the
     "What a use-case client does" paragraph above. End with the chain: View (client folder) → API controller → service →
     repository → tables. Drop the words "presenter" and "client controller".
2. **Other docs you wrote or are writing** (`docs\revision-mvc-db\` R8 files, `LAB-DOC-CHANGES.md`, the data dictionary,
   `REPORT.md` later): search for `Aperture\Controllers`, "client controller" and "view controller", and use the new names.
   Leave `docs\backend\BASELINE.md` as it was: it records the state at backend phase 0. Add one line under its title:
   "Client paths here predate 2026-12-12; the client's controllers are now `Aperture\Views\<Use Case>\*Client.cs`."
3. **`tools\checks\Check-Layers.ps1`**: add a rule 7, read-only on the client, reported like the others:
   - `Aperture\Controllers\` does not exist.
   - No `.cs` file under `Aperture\Views\` except `*Client.cs` matches `ApiClient\.\w+Async|OfflineStore|Lookups\.\w+Async`.
     (It passes today. `MainShellForm` subscribing to `ApiClient.SessionEnded` is an event, not a call, and doesn't match.)
4. **R8 safe stop:** run `Check-Layers.ps1` (now 7 rules) and the client build to a scratch `OutDir`. Record both in the R8
   evidence, then tag `mvcdb-r8` as planned.

## Don't

- Edit, move or rename anything under `Aperture\`, `Shared\` or the client harnesses in `tools\f*`, `tools\p*`, `tools\r*`.
- Rename the API controllers. `Aperture.api\Controllers\Tenant\HomeController.cs` and `SyncController.cs` keep their names;
  the client's are now `HomeClient` and `SyncClient`, so nothing clashes.
- Change the API's JSON. The client didn't change what it sends or reads.

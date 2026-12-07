# Gmail setup for retention offers (phase 8)

Aperture sends retention offers through the store's own Gmail account, using the Gmail API. You do this setup once, on your laptop. You make the Google credentials and type the secrets yourself. They never go into the repo, a chat or a log.

What you need: a Gmail account to send from (the "sending account"), and one or two addresses you own to receive the test emails (the "test recipients").

## 1. Create a Google Cloud project

1. Open the Google Cloud console: https://console.cloud.google.com/projectcreate
2. Name the project (for example `Aperture CRM`) and create it. Make sure it is the selected project at the top of the page.

## 2. Turn on the Gmail API

1. Open https://console.cloud.google.com/apis/library/gmail.googleapis.com
2. Click **Enable**.

## 3. Set up the OAuth consent screen

1. Open **Google Auth Platform** (https://console.cloud.google.com/auth/overview) and click **Get started** if asked.
2. App name: `Aperture CRM`. Support email: the sending account.
3. Audience: **External**. Leave the publishing status at **Testing**.
4. Under **Audience › Test users**, add the sending account. Only test users can connect while the app is in Testing.
5. Under **Data access**, add the scope `https://www.googleapis.com/auth/gmail.send` (Gmail API, "Send email on your behalf"). Add no other scope.

Google's own guide for these steps: https://developers.google.com/workspace/gmail/api/quickstart/dotnet (the "Configure the OAuth consent screen" part).

## 4. Create the Desktop app client

1. Open **Google Auth Platform › Clients** (https://console.cloud.google.com/auth/clients) and click **Create client**.
2. Application type: **Desktop app**. Name: `Aperture CRM desktop`.
3. Google shows a **Client ID** and a **Client secret**. Keep the page open for step 5. Don't paste them anywhere else.

Aperture uses the loopback redirect (`http://127.0.0.1:<random port>`) with PKCE, the method Google recommends for desktop apps: https://developers.google.com/identity/protocols/oauth2/native-app

## 5. Put the secrets in the API's user secrets

Open PowerShell in the `Aperture CRM` folder (the one with `Aperture.api`). Replace each `<…>` with your own value.

```powershell
dotnet user-secrets set "Google:ClientId" "<client id from step 4>" --project Aperture.api
```

```powershell
dotnet user-secrets set "Google:ClientSecret" "<client secret from step 4>" --project Aperture.api
```

```powershell
dotnet user-secrets set "Email:TestRecipients" "<your test address>;<a second test address>" --project Aperture.api
```

The server key encrypts the stored Gmail token. This makes a random 32-byte key and saves it without printing it:

```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); dotnet user-secrets set "Secrets:MasterKey" ([Convert]::ToBase64String($b)) --project Aperture.api
```

To check what is set (it prints the values, so don't screenshot it): `dotnet user-secrets list --project Aperture.api`.

If you change the server key later, the stored connection can't be read anymore. Connect Gmail again in Store settings.

## 6. Connect the store

1. Start the API and the client. Sign in as the store's Admin Client (`lenslight.admin` for Lens & Light).
2. Go to **Store settings › Email** and click **Connect Gmail**.
3. Your browser opens Google's sign-in. Choose the sending account and allow "Send email on your behalf". Google warns that the app isn't verified. That is expected while the app is in Testing: click **Continue**.
4. The browser says you can close the tab. Store settings now shows "Connected … by Rhea Domingo".

## Test mode

Test mode is on unless the person running the API sets `Email:TestMode` to `false`. A store setting can't turn it off. In test mode:

- Email goes only to the signed-in user's own address and to the test recipients.
- An email for anyone else goes to the signed-in user's address, or to the first test recipient when the user has none. The subject starts with `[TEST for <customer's address>]`.
- The demo users have no email address, so during the demo every offer goes to your **first test recipient**.
- All 260 seeded customers use `example.com` addresses, so no real customer can receive anything.

## Before the demo

- While the app is in Testing, Google ends the connection after 7 days. Store settings then shows "Expired · Reconnect". **Click Connect Gmail again on the day of the demo.**
- The unsubscribe link in each email points at the API's own address. With the API on localhost it only opens on this laptop, so show it working here.
- A personal Gmail account can send about 500 emails a day. The store's daily limit (Store settings › Email, default 100) stays below that.

## Hosted API

On a hosted API, set the same four values in the host's configuration instead of user secrets, using double underscores: `Google__ClientId`, `Google__ClientSecret`, `Email__TestRecipients`, `Secrets__MasterKey`. Never put them in `appsettings*.json`.

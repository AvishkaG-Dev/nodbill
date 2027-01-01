# Set up Microsoft Entra sign-in

You need this once for development. Use a separate tenant and separate registrations for real customers later. None of the values below is secret, and there is no client secret to create.

Menu names in the Microsoft portal change sometimes. If one differs, look for the closest match.

## 1. Create the external tenant

1. Open https://entra.microsoft.com and sign in.
2. Go to **Entra ID > Overview > Manage tenants > Create** and choose **External**.
3. Name it `Nodbill Development`. Suggested domain: `nodbilldev`.
4. Switch to the new tenant and copy its **Tenant ID**.

## 2. Register the API

1. **App registrations > New registration**. Name: `Nodbill API`. Accounts in this directory only. No redirect address.
2. Copy the **Application (client) ID**.
3. **Expose an API**: accept the suggested `api://<client ID>` address, then **Add a scope** named `access_as_user`.
4. **Manifest**: set `requestedAccessTokenVersion` to `2`.
5. **Token configuration > Add optional claim > Access** and add `email`. Nodbill compares it with the invited email. Without it, nobody can accept an invitation. If the portal offers to turn on the Microsoft Graph `email` permission, accept.

## 3. Register the web app

1. **New registration**. Name: `Nodbill Web`. Platform: **Single-page application**. Redirect address: `http://localhost:5173/login`.
2. Copy its **Application (client) ID**.
3. **API permissions > Add > My APIs > Nodbill API**, tick `access_as_user`, then **Grant admin consent**.
4. To sign in from the API page, open **Authentication** and add two more **Single-page application** addresses: `https://localhost:7080/swagger/oauth2-redirect.html` and `http://localhost:5080/swagger/oauth2-redirect.html`. Development only.

## 4. Sign-in page

1. **External Identities > User flows > New user flow**.
2. Choose **Email one-time passcode**, so customers need no password. Collect **Display name**.
3. Open the flow, then **Applications > Add** and choose `Nodbill Web`.

## 5. Tell Nodbill

Put the values in `backend/src/Nodbill.Api/appsettings.Development.json`, which Git ignores. Create it if it is missing:

| Setting | Value |
| --- | --- |
| `AzureAd:Instance` | `https://YOUR_TENANT_NAME.ciamlogin.com/` |
| `AzureAd:TenantId` | Tenant ID from part 1 |
| `AzureAd:ClientId` | `Nodbill API` client ID from part 2 |
| `Spa:ClientId` | `Nodbill Web` client ID from part 3 |

`appsettings.json` holds only placeholders, to show what a deployed API needs. Give a deployed API its values as environment settings, such as `AzureAd__TenantId`.

## 6. Prove it works

1. Start the API once to create the tables, then run `create-organization` with your own email address (see `backend/README.md`).
2. Start the API and the web app, open the printed link and sign in with that email.
3. Invite a second address and accept it in a private window. Then remove that person and check that access ends at once.
4. Record the result under AC9 in `docs/features/NB-001.md`.

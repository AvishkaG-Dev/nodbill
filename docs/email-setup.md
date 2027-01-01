# Email setup

Nodbill sends invitations and notices about quotes through any SMTP service. Only the settings change between services.

| Service | Use it for | Host | Port |
| --- | --- | --- | --- |
| Gmail | Testing. Free, no domain needed | `smtp.gmail.com` | 587 |
| Resend | Live. Needs your own domain | `smtp.resend.com` | 587 |

## Gmail for testing

1. Create a new Gmail account only for Nodbill.
2. Turn on 2-Step Verification in that Google account.
3. Create an app password at https://myaccount.google.com/apppasswords. Google shows 16 letters. Remove the spaces.
4. Fill in `Email` in `backend/src/Nodbill.Api/appsettings.Development.json`, which Git ignores. `Username` and the address in `From` are the new Gmail address.
5. Restart the backend and invite someone.

```json
"Email": {
  "Host": "smtp.gmail.com",
  "Port": 587,
  "Username": "your-new-address@gmail.com",
  "Password": "YOUR_APP_PASSWORD",
  "From": "Nodbill <your-new-address@gmail.com>"
}
```

Until the password is filled in, development saves emails as files in `.local/mail`. Outside development, invitations are refused.

## If an email does not arrive

- Look in the spam folder first.
- "The email could not be sent" on the Team page: search the backend log for "An email was not sent". `AuthenticationException` means the user name or app password is wrong.
- Notices about requests, quotes and decisions wait in the database. After a failure Nodbill tries again after 1, 5 and 30 minutes, 2 hours and 12 hours. Then it writes "was not sent after" to the backend log.
- Notices go out only while the backend runs. They go to the real address of each person, also in development.
- The link uses `App:PublicOrigin`. While that is `localhost`, the link opens only on the computer that runs Nodbill.

Never put a real password in `appsettings.json`, a document or a chat.

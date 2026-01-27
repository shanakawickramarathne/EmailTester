# SMSTester Email Sender

Small ASP.NET Core 9 Razor Pages app to send test emails through Microsoft 365 or Gmail SMTP with editable defaults, optional attachment, and a simple Bootstrap UI.

## Prerequisites
- .NET 9 SDK installed
- SMTP credentials:
  - Microsoft 365: username/password with SMTP enabled
  - Gmail: app password (SMTP enabled)

## Running locally
```bash
cd .
dotnet run
```
Then open the URL shown in the console (typically https://localhost:5001 or http://localhost:5000).

## Usage
- Pick a provider (Microsoft 365 or Gmail) to auto-fill host/port/security; adjust as needed.
- Enter username (from address), password/app password, recipient, subject, body, and optional attachment.
- Security options map to MailKit's socket options (StartTLS, SSL on connect, Auto, None).
- Click "Send test email" to send a single test message.

## Notes
- Credentials are used only for the test send and are not stored.
- Attachment uploads are kept in memory for the send.
- Adjust logging/exception handling as needed before production use.

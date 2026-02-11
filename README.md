# SMSTester Email Sender

Small ASP.NET Core 9 Razor Pages app to send test emails through Microsoft 365 (via Microsoft Graph OAuth) or Gmail (via SMTP) with editable defaults, optional attachment, and a simple Bootstrap UI.

## Prerequisites
- .NET 9 SDK installed
- For **Microsoft 365**: Azure AD app registration (TenantId, ClientId, ClientSecret)
  - OAuth credentials are entered directly in the web UI
  - See [OAUTH_SETUP.md](OAUTH_SETUP.md) for Azure app registration and API permissions setup
- For **Gmail**: App password (SMTP enabled)

## Configuration

### Microsoft 365 (OAuth)
1. Register an app in [Microsoft Entra Admin Center](https://entra.microsoft.com)
2. Configure API permissions: `Mail.Send` and `User.Read.All`
3. Enter your Tenant ID, Client ID, and Client Secret in the web UI when sending emails
4. See [OAUTH_SETUP.md](OAUTH_SETUP.md) for complete setup instructions

### Gmail (SMTP)
- Use your Gmail address and app-specific password

## Running locally
First, build the Tailwind CSS (one-time setup):
```bash
npm install
npm run build:css
```

Then run the application:
```bash
dotnet run
```

For development with live CSS updates:
```bash
npm run watch:css
```

Then open the URL shown in the console (typically https://localhost:5001 or http://localhost:5000).

## Usage
- **Microsoft 365**: 
  - Select "Microsoft 365 (OAuth)" provider
  - Enter Tenant ID, Client ID, and Client Secret in the form
  - Enter sender/recipient emails, subject, and body
  - SMTP fields are hidden - OAuth handles everything
- **Gmail**: 
  - Select "Gmail (SMTP)" provider  
  - Configure SMTP server, port, and encryption
  - Enter email/password and recipient
  - OAuth fields are hidden for Gmail
- Optional: Add subject, body, and attachment
- Click "Test Connection" to verify connectivity or "Send Email" to send

## Features
- ✅ Modern OAuth 2.0 authentication for Office 365
- ✅ OAuth credentials entered via UI (not stored in config files)
- ✅ Automatic credential cleanup after each operation
- ✅ Dynamic form fields based on email provider
- ✅ Traditional SMTP support for Gmail
- ✅ Connection testing before sending
- ✅ Attachment support for both providers
- ✅ Activity log with recent operations

## Notes
- OAuth credentials are entered in the UI and used only for the current request
- All secrets (OAuth and passwords) are cleared from memory after each operation
- Attachment uploads are kept in memory for the send
- Always use HTTPS in production to protect credentials in transit
- See [OAUTH_SETUP.md](OAUTH_SETUP.md) for Azure app registration and security best practices

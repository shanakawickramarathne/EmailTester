# Office 365 OAuth Configuration Guide

## Overview
This application uses **Microsoft Graph API with OAuth 2.0** for Office 365 email sending instead of basic authentication (which is deprecated). OAuth credentials are entered directly in the web UI for maximum security and flexibility.

## Prerequisites
You've already registered an app in Microsoft Entra (Azure AD) and have:
- ✅ Directory (tenant) ID
- ✅ Application (client) ID
- ✅ Client Secret Value

## Setup Steps

### 1. Configure API Permissions in Azure
Your registered app needs the following Microsoft Graph permissions:

1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to **Azure Active Directory** > **App registrations**
3. Select your registered application
4. Go to **API permissions** > **Add a permission** > **Microsoft Graph** > **Application permissions**
5. Add these permissions:
   - `Mail.Send` - Send mail as any user
   - `User.Read.All` - Read all users' full profiles (for connection testing)
6. Click **Grant admin consent** for your organization

### 2. How It Works

#### Office 365 (Microsoft Graph via UI)
- OAuth credentials (Tenant ID, Client ID, Client Secret) are entered **directly in the web form**
- No configuration files needed
- Credentials are used only for the current request and cleared immediately after
- More secure than storing credentials in config files

#### Gmail (SMTP - unchanged)
- Still uses traditional SMTP with username/password
- Requires an App Password if 2FA is enabled

### 3. Usage

#### For Office 365:
1. Run the application: `dotnet run`
2. Select "Microsoft 365 (OAuth)" as provider
3. The OAuth credential fields will appear:
   - **Tenant ID**: Enter your Directory (tenant) ID
   - **Client ID**: Enter your Application (client) ID  
   - **Client Secret**: Enter your Secret value
4. Enter the sender's email address (must be in your organization)
5. Enter recipient email and optional subject/body
6. Click "Test Connection" or "Send Email"
7. Credentials are cleared after each operation

#### For Gmail:
1. Select "Gmail (SMTP)" as provider
2. Configure SMTP settings (smtp.gmail.com:587, StartTLS)
3. Enter your Gmail address and password (or app-specific password)
4. Enter recipient email
5. Click "Test Connection" or "Send Email"

### 4. Running the Application

```powershell
dotnet build
dotnet run
```

Then open the URL shown (typically https://localhost:5001)

### 5. Troubleshooting

**Error: "Azure AD configuration is missing"**
- Make sure you've filled in all three OAuth fields: Tenant ID, Client ID, and Client Secret

**Error: "User not found"**
- Ensure the email address exists in your Microsoft 365 organization
- Verify the user has a valid email license

**Error: "Insufficient privileges"**
- Check that API permissions are granted in Azure Portal
- Ensure admin consent is provided for the permissions
- Verify `Mail.Send` and `User.Read.All` permissions are added

**Error: "Invalid client secret"**
- The secret may have expired
- Generate a new secret in Azure Portal
- Use the new secret value in the UI

### 6. Security Features

✅ **No credential storage**: OAuth credentials are never stored in configuration files or databases  
✅ **Memory-only**: Credentials exist only in memory during request processing  
✅ **Automatic cleanup**: All secrets are cleared from memory after each operation  
✅ **HTTPS required**: Always use HTTPS in production to protect credentials in transit  
✅ **Per-request authentication**: Each email operation authenticates independently

## Summary of Changes

### New Files:
- `Services/GraphEmailService.cs` - Microsoft Graph email service

### Modified Files:
- `Pages/Index.cshtml` - Added OAuth credential input fields (shown only for Microsoft 365)
- `Pages/Index.cshtml.cs` - Updated to handle OAuth credentials from UI
- `Program.cs` - Registered GraphEmailService
- `SMSTester.csproj` - Added Microsoft.Graph and Azure.Identity packages

### Key Features:
- ✅ OAuth 2.0 authentication for Office 365
- ✅ OAuth credentials entered directly in UI (not stored in config)
- ✅ Automatic credential cleanup after each operation
- ✅ Dynamic UI that shows/hides fields based on provider
- ✅ Attachment support via Microsoft Graph
- ✅ Maintains SMTP support for Gmail
- ✅ Connection testing for both providers
- ✅ Detailed logging and error handling

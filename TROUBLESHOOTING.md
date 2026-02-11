# Troubleshooting: "The requested user is invalid" Error

## Issue
You're getting: **"The requested user 'noreply@post.enadoc.com' is invalid"**

## Cause
This error occurs when the email address doesn't exist as a user/mailbox in your Microsoft 365 tenant.

## Solutions

### Option 1: Use an Existing User Email (Recommended)
Replace `noreply@post.enadoc.com` with an **existing mailbox** in your Microsoft 365 tenant:

1. The email must be a real user or shared mailbox in your organization
2. The mailbox must be licensed and active
3. Update the `FromEmail` default value in [Index.cshtml.cs](Pages/Index.cshtml.cs):

```csharp
public string FromEmail { get; set; } = "yourname@post.enadoc.com"; // Use your actual email
```

### Option 2: Create a Shared Mailbox for "noreply"
If you want to use `noreply@post.enadoc.com`:

1. Go to [Microsoft 365 Admin Center](https://admin.microsoft.com)
2. Navigate to **Teams & groups** > **Shared mailboxes**
3. Click **Add a shared mailbox**
4. Create: `noreply@post.enadoc.com`
5. Ensure it's active and properly configured

### Option 3: Verify Current Mailboxes
Check which mailboxes exist in your tenant:

1. Go to [Microsoft 365 Admin Center](https://admin.microsoft.com)
2. Navigate to **Users** > **Active users**
3. Or check **Teams & groups** > **Shared mailboxes**
4. Use an email from this list

## Required Microsoft Graph Permissions

Ensure your Azure AD app has these permissions with **admin consent granted**:

- ✅ **Mail.Send** (Application permission)
- ✅ **User.Read.All** (Application permission)

### How to Verify/Add Permissions:
1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to **Azure Active Directory** > **App registrations**
3. Select your app: `08d082a8-68ef-4771-8dcc-72235a71cb1e`
4. Go to **API permissions**
5. Verify both permissions are listed as **Granted**
6. If not granted, click **Grant admin consent for [your organization]**

## After Making Changes
1. Update the `FromEmail` value in your code
2. Restart the application
3. Try sending again

## Testing
Before sending, click **Test Connection** to verify:
- The user exists
- The credentials are correct
- The permissions are properly configured

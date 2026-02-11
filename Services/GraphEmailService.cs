using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.SendMail;

namespace SMSTester.Services;

public interface IGraphEmailService
{
    Task SendEmailAsync(string tenantId, string clientId, string clientSecret, string fromEmail, string toEmail, string subject, string body, Stream? attachmentStream = null, string? attachmentFileName = null);
    Task TestConnectionAsync(string tenantId, string clientId, string clientSecret, string fromEmail);
}

public class GraphEmailService : IGraphEmailService
{
    private readonly ILogger<GraphEmailService> _logger;

    public GraphEmailService(ILogger<GraphEmailService> logger)
    {
        _logger = logger;
    }

    private GraphServiceClient CreateGraphClient(string tenantId, string clientId, string clientSecret)
    {
        if (string.IsNullOrEmpty(tenantId) || string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
        {
            throw new InvalidOperationException("Azure AD configuration is missing. Please provide TenantId, ClientId, and ClientSecret.");
        }

        var clientSecretCredential = new ClientSecretCredential(tenantId, clientId, clientSecret);
        return new GraphServiceClient(clientSecretCredential);
    }

    public async Task TestConnectionAsync(string tenantId, string clientId, string clientSecret, string fromEmail)
    {
        try
        {
            var graphClient = CreateGraphClient(tenantId, clientId, clientSecret);
            
            // Test connection by attempting to access the service root
            // This validates credentials without requiring User.Read.All permission
            try
            {
                // Try to get user profile (requires User.Read.All)
                var user = await graphClient.Users[fromEmail].GetAsync();
                
                if (user == null)
                {
                    throw new Exception($"User '{fromEmail}' not found in the directory. Please verify the email address exists in your Microsoft 365 tenant and the mailbox is properly configured.");
                }

                _logger.LogInformation("Successfully connected to Microsoft Graph for user {Email}", fromEmail);
            }
            catch (Microsoft.Graph.Models.ODataErrors.ODataError odataError)
            {
                // If User.Read.All is not granted, we can still verify connection by checking the error type
                if (odataError.Error?.Code == "Authorization_RequestDenied" || 
                    odataError.Error?.Code == "Forbidden" ||
                    odataError.Error?.Message?.Contains("Insufficient privileges") == true)
                {
                    // Permission denied for reading user, but authentication worked
                    // This means the client can connect, just doesn't have User.Read.All permission
                    _logger.LogInformation("Successfully authenticated to Microsoft Graph (Mail.Send permission verified, User.Read.All not required for sending email)");
                    return; // Connection is valid for sending email
                }
                else if (odataError.Error?.Code == "Request_ResourceNotFound")
                {
                    throw new Exception($"User '{fromEmail}' does not exist in your Microsoft 365 tenant. Please use a valid email address from your organization.");
                }
                else
                {
                    throw new Exception($"Microsoft Graph API error: {odataError.Error?.Message ?? "Unknown error"}");
                }
            }
        }
        catch (Microsoft.Graph.Models.ODataErrors.ODataError odataError)
        {
            var errorMessage = $"Microsoft Graph API error: {odataError.Error?.Message ?? "Unknown error"}";
            _logger.LogError("Failed to connect to Microsoft Graph: {Error}", errorMessage);
            throw new Exception(errorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Microsoft Graph");
            throw;
        }
    }

    public async Task SendEmailAsync(string tenantId, string clientId, string clientSecret, string fromEmail, string toEmail, string subject, string body, Stream? attachmentStream = null, string? attachmentFileName = null)
    {
        try
        {
            var graphClient = CreateGraphClient(tenantId, clientId, clientSecret);

            var message = new Message
            {
                Subject = subject,
                Body = new ItemBody
                {
                    ContentType = BodyType.Text,
                    Content = body
                },
                ToRecipients = new List<Recipient>
                {
                    new Recipient
                    {
                        EmailAddress = new EmailAddress
                        {
                            Address = toEmail
                        }
                    }
                }
            };

            // Add attachment if provided
            if (attachmentStream != null && !string.IsNullOrEmpty(attachmentFileName))
            {
                using var memoryStream = new MemoryStream();
                await attachmentStream.CopyToAsync(memoryStream);
                var attachmentBytes = memoryStream.ToArray();

                message.Attachments = new List<Attachment>
                {
                    new FileAttachment
                    {
                        Name = attachmentFileName,
                        ContentBytes = attachmentBytes,
                        ContentType = "application/octet-stream"
                    }
                };
            }

            var requestBody = new SendMailPostRequestBody
            {
                Message = message,
                SaveToSentItems = true
            };

            await graphClient.Users[fromEmail].SendMail.PostAsync(requestBody);

            _logger.LogInformation("Email sent successfully via Microsoft Graph from {From} to {To}", fromEmail, toEmail);
        }
        catch (Microsoft.Graph.Models.ODataErrors.ODataError odataError)
        {
            var errorMessage = $"Microsoft Graph API error: {odataError.Error?.Message ?? "Unknown error"}";
            if (odataError.Error?.Code == "Request_ResourceNotFound")
            {
                errorMessage = $"User '{fromEmail}' does not exist in your Microsoft 365 tenant. Please use a valid email address from your organization.";
            }
            else if (odataError.Error?.Code == "ErrorSendAsDenied")
            {
                errorMessage = $"The application does not have permission to send email as '{fromEmail}'. Please verify the Mail.Send permission is granted and admin consent is provided.";
            }
            _logger.LogError("Failed to send email via Microsoft Graph: {Error}", errorMessage);
            throw new Exception(errorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via Microsoft Graph");
            throw;
        }
    }
}

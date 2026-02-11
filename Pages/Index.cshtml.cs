using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MimeKit;
using System.Collections.Concurrent;
using SMSTester.Services;

namespace SMSTester.Pages;

public enum EmailProvider
{
    Microsoft365,
    Gmail,
    Custom
}

public enum SecurityOption
{
    StartTls,
    SslOnConnect,
    None,
    Auto
}

public class EmailInput
{
    [Required]
    public EmailProvider Provider { get; set; } = EmailProvider.Microsoft365;

    // OAuth credentials for Microsoft 365
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string FromEmail { get; set; } = "noreply@example.com";

    // Password is only required for Gmail (SMTP)
    public string Password { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string ToEmail { get; set; } = "client@example.com";

    // SMTP fields - only required for Gmail
    public string? Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public SecurityOption Security { get; set; } = SecurityOption.StartTls;

    [MaxLength(200)]
    public string? Subject { get; set; } = "Test email";

    [MaxLength(4000)]
    public string? Body { get; set; } = "This is a test email from SMSTester.";

    public IFormFile? Attachment { get; set; }
}

public record EmailLogEntry(DateTimeOffset Timestamp, string Action, EmailProvider Provider, string To, string Subject, bool Success, string StatusMessage);

public interface IEmailLogStore
{
    void Add(EmailLogEntry entry);
    IReadOnlyList<EmailLogEntry> GetLatest(int count);
}

public class InMemoryEmailLogStore : IEmailLogStore
{
    private readonly ConcurrentQueue<EmailLogEntry> _entries = new();
    private const int MaxEntries = 200;

    public void Add(EmailLogEntry entry)
    {
        _entries.Enqueue(entry);
        while (_entries.Count > MaxEntries && _entries.TryDequeue(out _)) { }
    }

    public IReadOnlyList<EmailLogEntry> GetLatest(int count)
    {
        return _entries.Reverse().Take(count).ToList();
    }
}

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;
    private readonly IEmailLogStore _logStore;
    private readonly IGraphEmailService _graphEmailService;

    private record EmailDefaults(string Host, int Port, SecurityOption Security);

    private static readonly Dictionary<EmailProvider, EmailDefaults> ProviderDefaults = new()
    {
        { EmailProvider.Microsoft365, new("smtp.office365.com", 587, SecurityOption.StartTls) },
        { EmailProvider.Gmail, new("smtp.gmail.com", 587, SecurityOption.StartTls) },
        { EmailProvider.Custom, new("smtp.example.com", 587, SecurityOption.StartTls) }
    };

    [BindProperty]
    public EmailInput Input { get; set; } = new();

    public string? StatusMessage { get; set; }

    public bool IsSuccess { get; set; }

    public IReadOnlyList<EmailLogEntry> RecentLogs { get; private set; } = Array.Empty<EmailLogEntry>();

    public long? SmtpTestLatencyMs { get; private set; }

    public long? GraphSendLatencyMs { get; private set; }

    public IndexModel(ILogger<IndexModel> logger, IEmailLogStore logStore, IGraphEmailService graphEmailService)
    {
        _logger = logger;
        _logStore = logStore;
        _graphEmailService = graphEmailService;
    }

    public void OnGet()
    {
        // Initialize with default values from EmailInput class
        Input = new EmailInput();
        RecentLogs = _logStore.GetLatest(25);
    }

    public async Task<IActionResult> OnPostSendAsync()
    {
        return await ProcessAsync(sendEmail: true);
    }

    public async Task<IActionResult> OnPostTestAsync()
    {
        return await ProcessAsync(sendEmail: false);
    }

    private EmailInput BuildDefaultInput(EmailProvider provider)
    {
        var defaults = ProviderDefaults[provider];
        return new EmailInput
        {
            Provider = provider,
            Host = defaults.Host,
            Port = defaults.Port,
            Security = defaults.Security,
            Subject = "Test email",
            Body = "This is a test email from SMSTester."
        };
    }

    private async Task<IActionResult> ProcessAsync(bool sendEmail)
    {
        ApplyProviderDefaultsIfMissing();

        // Clear validation errors for fields that don't apply to the selected provider
        if (Input.Provider == EmailProvider.Microsoft365)
        {
            // Clear SMTP-related validation errors for Microsoft 365
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.Host)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.Port)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.Security)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.Password)}");
        }
        else if (Input.Provider == EmailProvider.Gmail || Input.Provider == EmailProvider.Custom)
        {
            // Clear OAuth-related validation errors for Gmail/Custom
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.TenantId)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.ClientId)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.ClientSecret)}");
        }

        // Validate password only for Gmail/Custom
        if ((Input.Provider == EmailProvider.Gmail || Input.Provider == EmailProvider.Custom) && string.IsNullOrEmpty(Input.Password))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Password)}", "Password is required for Gmail");
        }

        // Validate SMTP fields only for Gmail/Custom
        if (Input.Provider == EmailProvider.Gmail || Input.Provider == EmailProvider.Custom)
        {
            if (string.IsNullOrWhiteSpace(Input.Host))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Host)}", "SMTP host is required");
            }
            if (Input.Port <= 0 || Input.Port > 65535)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Port)}", "Port must be between 1 and 65535");
            }
        }

        // Validate OAuth credentials for Microsoft 365
        if (Input.Provider == EmailProvider.Microsoft365)
        {
            if (string.IsNullOrWhiteSpace(Input.TenantId))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.TenantId)}", "Tenant ID is required for Microsoft 365");
            }
            if (string.IsNullOrWhiteSpace(Input.ClientId))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.ClientId)}", "Client ID is required for Microsoft 365");
            }
            if (string.IsNullOrWhiteSpace(Input.ClientSecret))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.ClientSecret)}", "Client Secret is required for Microsoft 365");
            }
        }

        if (!ModelState.IsValid)
        {
            StatusMessage = "Please fix the validation errors and try again.";
            RecentLogs = _logStore.GetLatest(25);
            return Page();
        }

        try
        {
            // Use Microsoft Graph for Office 365
            if (Input.Provider == EmailProvider.Microsoft365)
            {
                _logger.LogInformation("Microsoft Graph {Action} attempt for {Email}",
                    sendEmail ? "send" : "connect", Input.FromEmail);

                if (sendEmail)
                {
                    var sw = Stopwatch.StartNew();
                    Stream? attachmentStream = null;
                    string? attachmentFileName = null;

                    if (Input.Attachment is { Length: > 0 })
                    {
                        var memStream = new MemoryStream();
                        await Input.Attachment.CopyToAsync(memStream);
                        memStream.Position = 0;
                        attachmentStream = memStream;
                        attachmentFileName = Input.Attachment.FileName;
                    }

                    await _graphEmailService.SendEmailAsync(
                        Input.TenantId.Trim(),
                        Input.ClientId.Trim(),
                        Input.ClientSecret.Trim(),
                        Input.FromEmail.Trim(),
                        Input.ToEmail.Trim(),
                        Input.Subject ?? "(no subject)",
                        Input.Body ?? string.Empty,
                        attachmentStream,
                        attachmentFileName);

                    attachmentStream?.Dispose();

                    sw.Stop();
                    GraphSendLatencyMs = sw.ElapsedMilliseconds;
                }
                else
                {
                    await _graphEmailService.TestConnectionAsync(
                        Input.TenantId.Trim(),
                        Input.ClientId.Trim(),
                        Input.ClientSecret.Trim(),
                        Input.FromEmail.Trim());
                }

                IsSuccess = true;
                StatusMessage = sendEmail ? "Email sent successfully via Microsoft Graph." : "Connection successful via Microsoft Graph.";

                _logger.LogInformation("Microsoft Graph {Action} succeeded for {Email}",
                    sendEmail ? "send" : "connect", Input.FromEmail);

                _logStore.Add(new EmailLogEntry(DateTimeOffset.UtcNow,
                    sendEmail ? "Send" : "Test",
                    Input.Provider,
                    Input.ToEmail,
                    Input.Subject ?? string.Empty,
                    true,
                    StatusMessage ?? ""));
            }
            // Use SMTP for Gmail
            else
            {
                _logger.LogInformation("SMTP {Action} attempt via {Provider} host={Host} port={Port} security={Security}",
                    sendEmail ? "send" : "connect", Input.Provider, Input.Host, Input.Port, Input.Security);

                using var client = new SmtpClient();
                var socketOption = MapSecurity(Input.Security);

                Stopwatch? sw = null;
                if (!sendEmail)
                {
                    sw = Stopwatch.StartNew();
                }

                await client.ConnectAsync(Input.Host?.Trim() ?? "smtp.gmail.com", Input.Port, socketOption);
                await client.AuthenticateAsync(Input.FromEmail.Trim(), Input.Password);

                if (sendEmail)
                {
                    var message = BuildMessageFromInput(Input);
                    await client.SendAsync(message);
                }

                await client.DisconnectAsync(true);

                if (sw is not null)
                {
                    sw.Stop();
                    SmtpTestLatencyMs = sw.ElapsedMilliseconds;
                }

                IsSuccess = true;
                StatusMessage = sendEmail ? "Email sent successfully." : "Connection successful.";

                _logger.LogInformation("SMTP {Action} succeeded via {Provider} host={Host} port={Port}",
                    sendEmail ? "send" : "connect", Input.Provider, Input.Host, Input.Port);

                _logStore.Add(new EmailLogEntry(DateTimeOffset.UtcNow,
                    sendEmail ? "Send" : "Test",
                    Input.Provider,
                    Input.ToEmail,
                    Input.Subject ?? string.Empty,
                    true,
                    StatusMessage ?? ""));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email operation failed via {Provider}", Input.Provider);
            StatusMessage = sendEmail
                ? $"Send failed: {ex.Message}"
                : $"Connection failed: {ex.Message}";
            Console.Error.WriteLine($"[{DateTimeOffset.UtcNow:u}] Email {(sendEmail ? "send" : "connect")} failed: {ex.Message}");

            _logStore.Add(new EmailLogEntry(DateTimeOffset.UtcNow,
                sendEmail ? "Send" : "Test",
                Input.Provider,
                Input.ToEmail,
                Input.Subject ?? string.Empty,
                false,
                StatusMessage ?? ex.Message));
        }

        RecentLogs = _logStore.GetLatest(25);
        Input.Password = string.Empty; // clear secrets after use
        Input.ClientSecret = string.Empty; // clear OAuth secrets after use

        return Page();
    }

    private void ApplyProviderDefaultsIfMissing()
    {
        var defaults = ProviderDefaults[Input.Provider];
        if (string.IsNullOrWhiteSpace(Input.Host))
        {
            Input.Host = defaults.Host;
        }

        if (Input.Port <= 0)
        {
            Input.Port = defaults.Port;
        }
    }

    private static SecureSocketOptions MapSecurity(SecurityOption option) => option switch
    {
        SecurityOption.None => SecureSocketOptions.None,
        SecurityOption.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SecurityOption.Auto => SecureSocketOptions.Auto,
        _ => SecureSocketOptions.StartTls
    };

    private MimeMessage BuildMessageFromInput(EmailInput input)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(input.FromEmail, input.FromEmail));
        message.To.Add(MailboxAddress.Parse(input.ToEmail));
        message.Subject = string.IsNullOrWhiteSpace(input.Subject) ? "(no subject)" : input.Subject;

        var builder = new BodyBuilder
        {
            TextBody = input.Body ?? string.Empty
        };

        if (input.Attachment is { Length: > 0 })
        {
            using var stream = new MemoryStream();
            input.Attachment.CopyTo(stream);
            builder.Attachments.Add(input.Attachment.FileName, stream.ToArray());
        }

        message.Body = builder.ToMessageBody();
        return message;
    }
}

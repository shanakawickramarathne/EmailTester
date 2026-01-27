using System.ComponentModel.DataAnnotations;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MimeKit;

namespace SMSTester.Pages;

public enum EmailProvider
{
    Microsoft365,
    Gmail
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

    [Required, EmailAddress]
    public string FromEmail { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string ToEmail { get; set; } = string.Empty;

    [Required]
    public string Host { get; set; } = "smtp.office365.com";

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    [Required]
    public SecurityOption Security { get; set; } = SecurityOption.StartTls;

    [MaxLength(200)]
    public string? Subject { get; set; } = "Test email";

    [MaxLength(4000)]
    public string? Body { get; set; } = "This is a test email from SMSTester.";

    public IFormFile? Attachment { get; set; }
}

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;

    private record EmailDefaults(string Host, int Port, SecurityOption Security);

    private static readonly Dictionary<EmailProvider, EmailDefaults> ProviderDefaults = new()
    {
        { EmailProvider.Microsoft365, new("smtp.office365.com", 587, SecurityOption.StartTls) },
        { EmailProvider.Gmail, new("smtp.gmail.com", 587, SecurityOption.StartTls) }
    };

    [BindProperty]
    public EmailInput Input { get; set; } = new();

    public string? StatusMessage { get; set; }

    public bool IsSuccess { get; set; }

    public IndexModel(ILogger<IndexModel> logger)
    {
        _logger = logger;
    }

    public void OnGet()
    {
        Input = BuildDefaultInput(EmailProvider.Microsoft365);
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

        if (!ModelState.IsValid)
        {
            StatusMessage = "Please fix the validation errors and try again.";
            return Page();
        }

        try
        {
            using var client = new SmtpClient();
            var socketOption = MapSecurity(Input.Security);

            await client.ConnectAsync(Input.Host.Trim(), Input.Port, socketOption);
            await client.AuthenticateAsync(Input.FromEmail.Trim(), Input.Password);

            if (sendEmail)
            {
                var message = BuildMessageFromInput(Input);
                await client.SendAsync(message);
            }

            await client.DisconnectAsync(true);

            IsSuccess = true;
            StatusMessage = sendEmail ? "Email sent successfully." : "Connection successful.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email operation failed via {Provider}", Input.Provider);
            StatusMessage = sendEmail
                ? $"Send failed: {ex.Message}"
                : $"Connection failed: {ex.Message}";
        }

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

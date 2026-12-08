using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace NovaStore.BusinessLogic.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;

    public SmtpEmailSender(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendAsync(string email, string subject, string message)
    {
        var host = _configuration["Email:Smtp:Host"];
        var from = _configuration["Email:Smtp:FromAddress"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Email SMTP settings are not configured.");

        using var mail = new MailMessage(from, email, subject, message);
        using var client = new SmtpClient(host, _configuration.GetValue<int?>("Email:Smtp:Port") ?? 587)
        {
            EnableSsl = _configuration.GetValue("Email:Smtp:EnableSsl", true)
        };

        var username = _configuration["Email:Smtp:Username"];
        var password = _configuration["Email:Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password);

        await client.SendMailAsync(mail);
    }
}

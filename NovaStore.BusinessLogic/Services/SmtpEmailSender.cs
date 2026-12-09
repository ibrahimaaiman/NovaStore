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
        var host = _configuration["Email:Smtp:Host"] ?? "smtp.gmail.com";
        var username = _configuration["Email:Smtp:Username"];
        var password = _configuration["Email:Smtp:Password"];
        var from = _configuration["Email:Smtp:FromAddress"] ?? username;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Gmail SMTP credentials are not configured.");

        using var mail = new MailMessage(from, email, subject, message);
        using var client = new SmtpClient(host, _configuration.GetValue<int?>("Email:Smtp:Port") ?? 587)
        {
            EnableSsl = _configuration.GetValue("Email:Smtp:EnableSsl", true)
        };

        client.Credentials = new NetworkCredential(username, password);

        await client.SendMailAsync(mail);
    }
}

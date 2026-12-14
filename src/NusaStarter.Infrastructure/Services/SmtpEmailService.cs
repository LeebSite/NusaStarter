using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NusaStarter.Application.Common.Interfaces;

namespace NusaStarter.Infrastructure.Services;

// Pengiriman email lewat SMTP bawaan .NET.
// Kalau Email:Host belum diisi, email hanya dicatat di log
// supaya development lokal tetap jalan tanpa server email.
public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var host = _config["Email:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation(
                "Email belum dikonfigurasi. Email ke {ToEmail} dengan subjek {Subject} hanya dicatat di log.",
                toEmail, subject);
            _logger.LogDebug("Isi email untuk {ToEmail}: {Body}", toEmail, htmlBody);
            return;
        }

        var port = int.TryParse(_config["Email:Port"], out var parsedPort) ? parsedPort : 587;
        var username = _config["Email:Username"];
        var password = _config["Email:Password"];
        var from = _config["Email:From"] ?? username ?? "no-reply@nusastarter.local";
        var useSsl = !bool.TryParse(_config["Email:UseSsl"], out var parsedSsl) || parsedSsl;

        using var message = new MailMessage(from, toEmail, subject, htmlBody)
        {
            IsBodyHtml = true
        };
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = useSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        await client.SendMailAsync(message, cancellationToken);
    }
}

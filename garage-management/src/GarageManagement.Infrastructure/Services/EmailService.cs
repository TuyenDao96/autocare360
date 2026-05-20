using GarageManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace GarageManagement.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var smtpHost = _configuration["Email:SmtpHost"] ?? "localhost";
        var smtpPort = int.Parse(_configuration["Email:SmtpPort"] ?? "25");
        var smtpUser = _configuration["Email:SmtpUser"];
        var smtpPassword = _configuration["Email:SmtpPassword"];
        var fromAddress = _configuration["Email:FromAddress"] ?? "noreply@garage.local";
        var fromName = _configuration["Email:FromName"] ?? "Garage Management";

        using var client = new SmtpClient(smtpHost, smtpPort);
        if (!string.IsNullOrEmpty(smtpUser))
        {
            client.Credentials = new NetworkCredential(smtpUser, smtpPassword);
            client.EnableSsl = true;
        }

        var message = new MailMessage
        {
            From = new MailAddress(fromAddress, fromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(to);

        await client.SendMailAsync(message);
    }

    public async Task SendVerificationEmailAsync(string to, string tenantName, string verificationUrl)
    {
        var subject = "Verify your Garage Management account";
        var body = $"""
            <h2>Welcome to Garage Management, {tenantName}!</h2>
            <p>Please verify your email address to activate your account.</p>
            <p><a href="{verificationUrl}" style="background:#1890ff;color:white;padding:10px 20px;text-decoration:none;border-radius:4px;">Verify Email</a></p>
            <p>Or copy this link: {verificationUrl}</p>
            <p>This link expires in 24 hours.</p>
            """;

        await SendEmailAsync(to, subject, body);
    }
}

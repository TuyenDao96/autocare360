namespace GarageManagement.Application.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlBody);
    Task SendVerificationEmailAsync(string to, string tenantName, string verificationUrl);
}

namespace GarageManagement.Application.Interfaces;

public interface IOtpService
{
    Task<string> GenerateOtpAsync(string phone);
    Task<bool> VerifyOtpAsync(string phone, string otp);
}

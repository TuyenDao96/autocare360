namespace GarageManagement.Application.Interfaces;

public interface IZaloOaService
{
    Task<string> GetAuthorizationUrlAsync(Guid tenantId, string redirectUri);
    Task ExchangeCodeForTokenAsync(Guid tenantId, string code, string redirectUri);
    Task SendMessageAsync(Guid tenantId, string phoneNumber, string message, string messageType);
    Task<bool> IsConnectedAsync(Guid tenantId);
    Task DisconnectAsync(Guid tenantId);
}

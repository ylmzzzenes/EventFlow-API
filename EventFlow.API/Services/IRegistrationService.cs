namespace EventFlow.API.Services;

public interface IRegistrationService
{
    Task<ServiceResult> RegisterAsync(int eventId, string userId);

    Task<ServiceResult> CancelRegistrationAsync(int eventId, string userId);
}

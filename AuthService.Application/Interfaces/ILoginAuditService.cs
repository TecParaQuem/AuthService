namespace AuthService.Application.Interfaces
{
    public interface ILoginAuditService
    {
        Task LogFailedAttemptAsync(string email, string reason, string ipAddress, string requestId);
    }

}

using AuthService.Domain.Entities;

namespace AuthService.Application.Interfaces
{
    public interface ILoginAuditRepository
    {
        Task AddAsync(LoginAudit audit);
    }
}

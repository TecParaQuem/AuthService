using AuthService.Application.Interfaces;
using AuthService.Domain.Entities;
using AuthService.Infrastructure.Persistence;

namespace AuthService.Infrastructure.Repositories
{
    public class LoginAuditRepository : ILoginAuditRepository
    {
        private readonly AuthDbContext _context;

        public LoginAuditRepository(AuthDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(LoginAudit audit)
        {
            _context.LoginAudits.Add(audit);
            await _context.SaveChangesAsync();
        }
    }
}

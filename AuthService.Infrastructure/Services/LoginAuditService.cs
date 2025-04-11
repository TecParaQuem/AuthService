using System.Text.Json;
using AuthService.Application.Interfaces;
using AuthService.Common.Logging;
using AuthService.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;

namespace AuthService.Infrastructure.Services
{
    public class LoginAuditService : ILoginAuditService
    {
        private readonly IDistributedCache _cache;
        private readonly ILogHelper<LoginAuditService> _log;
        private readonly ILoginAuditRepository _repository;


        public LoginAuditService(IDistributedCache cache, ILogHelper<LoginAuditService> log, ILoginAuditRepository repository)
        {
            _cache = cache;
            _log = log;
            _repository = repository;
        }

        public async Task LogFailedAttemptAsync(string email, string reason, string ip, string requestId)
        {
            var entry = new LoginAuditEntry
            {
                Email = email,
                Reason = reason,
                Ip = ip,
                RequestId = requestId,
                Timestamp = DateTime.UtcNow
            };

            _log.Warn("Falha de login | Email: {Email} | Motivo: {Reason} | IP: {Ip} | RequestId: {RequestId}",
                      email, reason, ip, requestId);

            // Persistência no Redis (TTL de 30 min)
            var redisKey = $"login:fail:{email}:{Guid.NewGuid()}";
            var serialized = JsonSerializer.Serialize(entry);

            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            };

            await _cache.SetStringAsync(redisKey, serialized, options);

            // Persistência no banco de dados
            var audit = new LoginAudit
            {
                Email = entry.Email,
                Reason = entry.Reason,
                Ip = entry.Ip,
                RequestId = entry.RequestId,
                Timestamp = entry.Timestamp
            };

            await _repository.AddAsync(audit);
        }

        private class LoginAuditEntry
        {
            public string Email { get; set; }
            public string Reason { get; set; }
            public string Ip { get; set; }
            public string RequestId { get; set; }
            public DateTime Timestamp { get; set; }
        }
    }
}

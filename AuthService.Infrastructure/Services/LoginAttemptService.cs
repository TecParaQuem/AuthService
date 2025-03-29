using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AuthService.Application.Interfaces;
using AuthService.Common.Logging;
using Microsoft.Extensions.Caching.Distributed;

namespace AuthService.Infrastructure.Services
{
    public class LoginAttemptService : ILoginAttemptService
    {
        private readonly IDistributedCache _cache;
        private readonly ILogHelper<LoginAttemptService> _log;

        private const int MaxAttempts = 5;
        private static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

        public LoginAttemptService(IDistributedCache cache, ILogHelper<LoginAttemptService> log)
        {
            _cache = cache;
            _log = log;
        }

        public async Task<bool> IsBlockedAsync(string email)
        {
            var attempt = await _cache.GetStringAsync(GetKey(email));
            if (attempt == null) return false;

            var count = int.Parse(attempt);
            return count >= MaxAttempts;
        }

        public async Task IncrementAsync(string email)
        {
            var key = GetKey(email);
            var existing = await _cache.GetStringAsync(key);
            int count = existing != null ? int.Parse(existing) + 1 : 1;

            await _cache.SetStringAsync(key, count.ToString(), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = LockoutTime
            });

            _log.Warn("Tentativa de login #{Count} para: {Email}", count, email);
        }

        public async Task ResetAsync(string email)
        {
            await _cache.RemoveAsync(GetKey(email));
            _log.Info("Tentativas de login resetadas para: {Email}", email);
        }

        private string GetKey(string email) => $"login:fail:{email}";
    }
}

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AuthService.Common.Logging
{
    public class LogHelper<T> : ILogHelper<T>
    {
        private readonly ILogger<T> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LogHelper(ILogger<T> logger, IHttpContextAccessor httpContextAccessor)
        {
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        private string GetRequestId()
        {
            return _httpContextAccessor.HttpContext?.Items["X-Request-ID"]?.ToString() ?? "N/A";
        }

        private string GetClientIp()
        {
            return _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "N/A";
        }

        private string Prefix()
        {
            return $"[ReqId: {GetRequestId()} | IP: {GetClientIp()}]";
        }

        public void Info(string message, params object[] args)
        {
            _logger.LogInformation($"{Prefix()} {message}", args);
        }

        public void Warn(string message, params object[] args)
        {
            _logger.LogWarning($"{Prefix()} {message}", args);
        }

        public void Error(string message, Exception ex = null, params object[] args)
        {
            if (ex != null)
                _logger.LogError(ex, $"{Prefix()} {message}", args);
            else
                _logger.LogError($"{Prefix()} {message}", args);
        }
    }
}

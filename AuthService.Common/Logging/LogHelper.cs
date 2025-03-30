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

        public void Info(string message, params object[] args)
        {
            _logger.LogInformation($"[{GetRequestId()}] {message}", args);
        }

        public void Warn(string message, params object[] args)
        {
            _logger.LogWarning($"[{GetRequestId()}] {message}", args);
        }

        public void Error(string message, Exception ex = null, params object[] args)
        {
            if (ex != null)
                _logger.LogError(ex, $"[{GetRequestId()}] {message}", args);
            else
                _logger.LogError($"[{GetRequestId()}] {message}", args);
        }
    }
}

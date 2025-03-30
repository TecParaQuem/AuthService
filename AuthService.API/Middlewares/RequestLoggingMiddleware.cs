using AuthService.Common.Logging;
using System.Diagnostics;

namespace AuthService.API.Middlewares
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogHelper<RequestLoggingMiddleware> _logger;
        private static readonly string[] _ignoredPaths = new[] { "/swagger", "/health" };

        public RequestLoggingMiddleware(RequestDelegate next, ILogHelper<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.ToString();
            if (_ignoredPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var request = context.Request;

            _logger.Info("Requisição iniciada: {Method} {Path}", request.Method, request.Path);

            await _next(context);

            stopwatch.Stop();

            var statusCode = context.Response.StatusCode;
            _logger.Info("Requisição finalizada: {Method} {Path} {StatusCode} em {Duration}ms",
                request.Method, request.Path, statusCode, stopwatch.ElapsedMilliseconds);
        }
    }
}

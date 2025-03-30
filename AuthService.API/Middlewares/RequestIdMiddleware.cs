namespace AuthService.API.Middlewares
{
    public class RequestIdMiddleware
    {
        private const string HeaderName = "X-Request-ID";
        private readonly RequestDelegate _next;

        public RequestIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Headers.TryGetValue(HeaderName, out var requestId) || string.IsNullOrWhiteSpace(requestId))
            {
                requestId = Guid.NewGuid().ToString();
            }

            context.Items[HeaderName] = requestId.ToString();

            context.Response.OnStarting(() => {
                context.Response.Headers[HeaderName] = requestId;
                return Task.CompletedTask;
            });

            await _next(context);
        }
    }
}

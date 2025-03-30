using AuthService.API.Middlewares;

namespace AuthService.API.Extensions
{
    public static class RequestIdMiddlewareExtension
    {
        public static IApplicationBuilder UseRequestId(this IApplicationBuilder app)
        {
            return app.UseMiddleware<RequestIdMiddleware>();
        }
    }

}

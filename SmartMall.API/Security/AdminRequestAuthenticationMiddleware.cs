
using System.Security.Cryptography;
using System.Text;

namespace SmartMall.API.Security
{
    public class AdminRequestAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;

        public AdminRequestAuthenticationMiddleware(
            RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context,
            AdminRequestSignatureValidator validator,
            AdminRequestReplayProtection replayProtection)
        {
            // Protect only internal admin integration endpoints.
            if (!context.Request.Path.StartsWithSegments(
                "/internal/admin"))
            {
                await _next(context);
                return;
            }

            var timestamp =
                context.Request.Headers["X-Admin-Timestamp"].ToString();

            var nonce =
                context.Request.Headers["X-Admin-Nonce"].ToString();

            var signature =
                context.Request.Headers["X-Admin-Signature"].ToString();

            var bodyHash =
                context.Request.Headers["X-Admin-Body-SHA256"].ToString();

            if (string.IsNullOrWhiteSpace(timestamp) ||
                string.IsNullOrWhiteSpace(nonce) ||
                string.IsNullOrWhiteSpace(signature) ||
                string.IsNullOrWhiteSpace(bodyHash))
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;
                return;
            }

            // Read request body without consuming it.
            context.Request.EnableBuffering();

            using var memoryStream = new MemoryStream();

            await context.Request.Body.CopyToAsync(memoryStream);

            var bodyBytes = memoryStream.ToArray();

            context.Request.Body.Position = 0;

            var actualBodyHash = Convert.ToHexString(
                SHA256.HashData(bodyBytes));

            if (!string.Equals(
                actualBodyHash,
                bodyHash,
                StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;
                return;
            }

            var valid = validator.IsValid(
                context.Request.Method,
                context.Request.PathBase +
                context.Request.Path +
                context.Request.QueryString,
                timestamp,
                nonce,
                bodyHash,
                signature);

            if (!valid || !replayProtection.TryRegister(nonce))
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;
                return;
            }

            await _next(context);
        }
    }
}

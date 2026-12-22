
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace SmartMall.Admin.API.Security
{
    public class AdminRequestSigningHandler : DelegatingHandler
    {
        private readonly IConfiguration _configuration;

        public AdminRequestSigningHandler(
            IConfiguration configuration)
        {
            _configuration = configuration;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var secret = _configuration[
                "MainApi:SigningKey"];

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "Main API signing key is not configured.");
            }

            var key = Convert.FromBase64String(secret);

            // Read request body.
            byte[] bodyBytes = request.Content == null
                ? Array.Empty<byte>()
                : await request.Content.ReadAsByteArrayAsync(
                    cancellationToken);

            // Calculate SHA-256 body hash.
            var bodyHash = Convert.ToHexString(
                SHA256.HashData(bodyBytes));

            // Generate timestamp and unique nonce.
            var timestamp = DateTimeOffset.UtcNow
                .ToUnixTimeSeconds()
                .ToString();

            var nonce = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(16));

            // Build canonical request path.
            var path = request.RequestUri!.GetComponents(
                UriComponents.PathAndQuery,
                UriFormat.UriEscaped);

            path = "/" + path.TrimStart('/');

            // Construct the signed payload.
            var payload =
                $"{request.Method.Method}\n" +
                $"{path}\n" +
                $"{timestamp}\n" +
                $"{nonce}\n" +
                $"{bodyHash}";

            // Generate HMAC-SHA256 signature.
            using var hmac = new HMACSHA256(key);

            var signatureBytes = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(payload));

            var signature = Convert.ToBase64String(
                signatureBytes);

            // Attach authentication headers.
            request.Headers.Remove("X-Admin-Timestamp");
            request.Headers.Remove("X-Admin-Nonce");
            request.Headers.Remove("X-Admin-Body-SHA256");
            request.Headers.Remove("X-Admin-Signature");

            request.Headers.Add(
                "X-Admin-Timestamp", timestamp);

            request.Headers.Add(
                "X-Admin-Nonce", nonce);

            request.Headers.Add(
                "X-Admin-Body-SHA256", bodyHash);

            request.Headers.Add(
                "X-Admin-Signature", signature);

            return await base.SendAsync(
                request, cancellationToken);
        }
    }
}

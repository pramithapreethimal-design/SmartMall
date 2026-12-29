
using System.Security.Cryptography;
using System.Text;

namespace SmartMall.API.Security
{
    public class AdminRequestSignatureValidator
    {
        private readonly IConfiguration _configuration;

        public AdminRequestSignatureValidator(
            IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public bool IsValid(
            string method,
            string path,
            string timestamp,
            string nonce,
            string bodyHash,
            string signature)
        {
            var secret = _configuration[
                "AdminIntegration:SigningKey"];

            if (string.IsNullOrWhiteSpace(secret))
                return false;

            if (!long.TryParse(timestamp, out var unixTimestamp))
                return false;

            DateTimeOffset requestTime;

            try
            {
                requestTime =
                    DateTimeOffset.FromUnixTimeSeconds(unixTimestamp);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }

            var difference = Math.Abs(
                (DateTimeOffset.UtcNow - requestTime).TotalSeconds);

            if (difference > 60)
                return false;

            if (string.IsNullOrWhiteSpace(nonce) ||
                string.IsNullOrWhiteSpace(signature))
                return false;

            byte[] key;
            byte[] suppliedBytes;

            try
            {
                key = Convert.FromBase64String(secret);
                suppliedBytes = Convert.FromBase64String(signature);
            }
            catch (FormatException)
            {
                return false;
            }

            var payload =
                $"{method}\n{path}\n{timestamp}\n{nonce}\n{bodyHash}";

            using var hmac = new HMACSHA256(key);

            var expectedBytes = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(payload));

            return CryptographicOperations.FixedTimeEquals(
                expectedBytes,
                suppliedBytes);
        }
    }
}

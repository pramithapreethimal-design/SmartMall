
using System.Collections.Concurrent;

namespace SmartMall.API.Security
{
    public class AdminRequestReplayProtection
    {
        private readonly ConcurrentDictionary<string, DateTimeOffset>
            _usedNonces = new();

        public bool TryRegister(string nonce)
        {
            if (string.IsNullOrWhiteSpace(nonce))
                return false;

            var now = DateTimeOffset.UtcNow;

            // Remove expired nonce entries.
            foreach (var entry in _usedNonces)
            {
                if (entry.Value < now)
                {
                    _usedNonces.TryRemove(entry.Key, out _);
                }
            }

            // A nonce can only be used once.
            return _usedNonces.TryAdd(
                nonce,
                now.AddSeconds(60));
        }
    }
}

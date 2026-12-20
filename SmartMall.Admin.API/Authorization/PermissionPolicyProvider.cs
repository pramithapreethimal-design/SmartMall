
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace SmartMall.Admin.API.Authorization
{
    public class PermissionPolicyProvider : IAuthorizationPolicyProvider
    {
        private const string PolicyPrefix = "Permission:";

        private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

        public PermissionPolicyProvider(
            IOptions<AuthorizationOptions> options)
        {
            _fallbackPolicyProvider =
                new DefaultAuthorizationPolicyProvider(options);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        {
            return _fallbackPolicyProvider.GetDefaultPolicyAsync();
        }

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        {
            return _fallbackPolicyProvider.GetFallbackPolicyAsync();
        }

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            // Check whether this is a dynamic permission policy.
            if (policyName.StartsWith(
                PolicyPrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                var permission = policyName.Substring(
                    PolicyPrefix.Length);

                if (string.IsNullOrWhiteSpace(permission))
                {
                    return Task.FromResult<AuthorizationPolicy?>(null);
                }

                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(
                        new PermissionRequirement(permission))
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(policy);
            }

            // Use normal ASP.NET Core policies for other policy names.
            return _fallbackPolicyProvider.GetPolicyAsync(policyName);
        }
    }
}

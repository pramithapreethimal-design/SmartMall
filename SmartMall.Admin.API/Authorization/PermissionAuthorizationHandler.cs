
using Microsoft.AspNetCore.Authorization;

namespace SmartMall.Admin.API.Authorization
{
    public class PermissionAuthorizationHandler
        : AuthorizationHandler<PermissionRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            // Check whether the authenticated user has
            // the required permission claim in their JWT.

            var hasPermission = context.User.HasClaim(
                "permission",
                requirement.Permission);

            if (hasPermission)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}

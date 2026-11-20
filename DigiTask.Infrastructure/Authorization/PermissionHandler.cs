using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace DigiTask.Infrastructure.Authorization
{
    public class PermissionHandler
        : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public PermissionHandler(
            IRolePermissionRepository rolePermissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            if (context.User?.Identity?.IsAuthenticated != true)
            {
                return;
            }

            var roleClaim = context.User.FindFirst(ClaimTypes.Role)?.Value;

            if (string.IsNullOrWhiteSpace(roleClaim))
            {
                return;
            }

            if (!Enum.TryParse<RoleType>(roleClaim, out var role))
            {
                return;
            }

            var permissionRole = role == RoleType.Management
                ? RoleType.SuperAdmin
                : role;
            var hasPermission = await _rolePermissionRepository
                .HasPermissionAsync(permissionRole, requirement.Permission);

            if (hasPermission)
            {
                context.Succeed(requirement);
            }
        }
    }
}
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Permissions.Commands.UpdateRolePermission
{
    public class UpdateRolePermissionCommand
        : IRequest<UpdateRolePermissionDto>
    {
        public RoleType Role { get; set; }

        public List<int> PermissionIds { get; set; } = new();
    }

    public class UpdateRolePermissionCommandHandler
        : IRequestHandler<
            UpdateRolePermissionCommand,
            UpdateRolePermissionDto>
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public UpdateRolePermissionCommandHandler(
            IRolePermissionRepository rolePermissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
        }

        public async Task<UpdateRolePermissionDto> Handle(
            UpdateRolePermissionCommand request,
            CancellationToken cancellationToken)
        {
            if (!Enum.IsDefined(typeof(RoleType), request.Role))
            {
                throw new ArgumentException("Invalid role.");
            }

            await _rolePermissionRepository
                .DeleteByRoleAsync(request.Role);

            var rolePermissions = request.PermissionIds
                .Distinct()
                .Select(permissionId => new RolePermissionEntity
                {
                    Role = request.Role,
                    PermissionId = permissionId
                })
                .ToList();

            await _rolePermissionRepository
                .AddRangeAsync(rolePermissions);

            return new UpdateRolePermissionDto
            {
                Role = request.Role,
                PermissionIds = request.PermissionIds
            };
        }
    }
}
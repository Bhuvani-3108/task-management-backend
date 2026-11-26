using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Permissions.Queries.GetRolePermissionPreview
{
    public class GetRolePermissionPreviewQuery
        : IRequest<List<RolePermissionPreviewDto>>
    {
    }

    public class GetRolePermissionPreviewQueryHandler
        : IRequestHandler<
            GetRolePermissionPreviewQuery,
            List<RolePermissionPreviewDto>>
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IPermissionRepository _permissionRepository;

        public GetRolePermissionPreviewQueryHandler(
            IRolePermissionRepository rolePermissionRepository,
            IPermissionRepository permissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
            _permissionRepository = permissionRepository;
        }

        public async Task<List<RolePermissionPreviewDto>> Handle(
            GetRolePermissionPreviewQuery request,
            CancellationToken cancellationToken)
        {
            var permissions =
                await _permissionRepository.GetAllAsync();

            var rolePermissions =
                await _rolePermissionRepository.GetAllAsync();

            var result = permissions.Select(permission =>
                new RolePermissionPreviewDto
                {
                    Permission = permission.Name,

                    SuperAdmin = rolePermissions.Any(x =>
                        x.Role == RoleType.SuperAdmin &&
                        x.PermissionId == permission.Id),

                    TeamLead = rolePermissions.Any(x =>
                        x.Role == RoleType.TeamLead &&
                        x.PermissionId == permission.Id),

                    Employee = rolePermissions.Any(x =>
                        x.Role == RoleType.Employee &&
                        x.PermissionId == permission.Id),

                    Management = rolePermissions.Any(x =>
                        x.Role == RoleType.Management &&
                        x.PermissionId == permission.Id)
                })
                .ToList();

            return result;
        }
    }
}
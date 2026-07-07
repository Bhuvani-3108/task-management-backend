using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Permissions.Queries.GetPermissions
{
    public class GetPermissionsQuery : IRequest<List<PermissionDto>>
    {
    }

    public class GetPermissionsQueryHandler
        : IRequestHandler<GetPermissionsQuery, List<PermissionDto>>
    {
        private readonly IPermissionRepository _permissionRepository;

        public GetPermissionsQueryHandler(
            IPermissionRepository permissionRepository)
        {
            _permissionRepository = permissionRepository;
        }

        public async Task<List<PermissionDto>> Handle(    
            GetPermissionsQuery request,
            CancellationToken cancellationToken)
        {
            var permissions =
                await _permissionRepository.GetAllAsync();

            return permissions.Select(x => new PermissionDto
            {
                Id = x.Id,
                Name = x.Name
            }).ToList();
        }
    }
}
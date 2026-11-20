using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Admins.Queries.GetManagementUsers
{
    public class GetManagementUsersQuery : IRequest<List<AdminProfileDto>>
    {
    }

    public class GetManagementUsersQueryHandler
        : IRequestHandler<GetManagementUsersQuery, List<AdminProfileDto>>
    {
        private readonly IAdminRepository _adminRepository;

        public GetManagementUsersQueryHandler(IAdminRepository adminRepository)
        {
            _adminRepository = adminRepository;
        }

        public async Task<List<AdminProfileDto>> Handle(
            GetManagementUsersQuery request,
            CancellationToken cancellationToken)
        {
            var managementUsers = await _adminRepository.GetByRoleAsync(RoleType.Management);
            return managementUsers.Select(admin => new AdminProfileDto
            {
                Id = admin.Id,
                Name = admin.Name,
                Email = admin.Email,
                ProfileImageUrl = admin.ProfileImageUrl,
                Role = admin.Role
            }).ToList();
        }
    }
}

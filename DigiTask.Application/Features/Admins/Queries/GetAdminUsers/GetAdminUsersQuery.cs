using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Admins.Queries.GetAdminUsers
{
    public class GetAdminUsersQuery : IRequest<List<AdminProfileDto>>
    {
    }

    public class GetAdminUsersQueryHandler
        : IRequestHandler<GetAdminUsersQuery, List<AdminProfileDto>>
    {
        private readonly IAdminRepository _adminRepository;

        public GetAdminUsersQueryHandler(IAdminRepository adminRepository)
        {
            _adminRepository = adminRepository;
        }

        public async Task<List<AdminProfileDto>> Handle(
            GetAdminUsersQuery request,
            CancellationToken cancellationToken)
        {
            var admins = await _adminRepository.GetByRoleAsync(RoleType.SuperAdmin);

            return admins.Select(admin => new AdminProfileDto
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

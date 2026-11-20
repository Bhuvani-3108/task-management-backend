using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Admins.Queries.GetAdminProfile
{
    public class GetAdminProfileQuery : IRequest<AdminProfileDto>
    {
        public int Id { get; set; }
    }

    public class GetAdminProfileQueryHandler
        : IRequestHandler<GetAdminProfileQuery, AdminProfileDto>
    {
        private readonly IAdminRepository _adminRepository;

        public GetAdminProfileQueryHandler(IAdminRepository adminRepository)
        {
            _adminRepository = adminRepository;
        }

        public async Task<AdminProfileDto> Handle(
            GetAdminProfileQuery request,
            CancellationToken cancellationToken)
        {
            var admin = await _adminRepository.GetByIdAsync(request.Id);
            if (admin == null)
                throw new KeyNotFoundException("Admin profile not found.");

            return new AdminProfileDto
            {
                Id = admin.Id,
                Name = admin.Name,
                Email = admin.Email,
                ProfileImageUrl = admin.ProfileImageUrl,
                Role = admin.Role
            };
        }
    }
}

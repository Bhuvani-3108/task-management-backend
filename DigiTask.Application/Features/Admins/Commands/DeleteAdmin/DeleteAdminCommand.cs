using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Admins.Commands.DeleteAdmin
{
    public class DeleteAdminCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class DeleteAdminCommandHandler : IRequestHandler<DeleteAdminCommand, bool>
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IFileService _fileService;
        private readonly ICurrentUserService _currentUserService;

        public DeleteAdminCommandHandler(
            IAdminRepository adminRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IFileService fileService,
            ICurrentUserService currentUserService)
        {
            _adminRepository = adminRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _fileService = fileService;
            _currentUserService = currentUserService;
        }

        public async Task<bool> Handle(
            DeleteAdminCommand request,
            CancellationToken cancellationToken)
        {
            var admin = await _adminRepository.GetByIdAsync(request.Id);
            if (admin == null || admin.Role != RoleType.SuperAdmin)
                throw new KeyNotFoundException("Admin profile not found.");

            if (request.Id == _currentUserService.UserId)
                throw new InvalidOperationException("An admin cannot delete their own account.");

            var admins = await _adminRepository.GetByRoleAsync(RoleType.SuperAdmin);
            if (admins.Count <= 1)
                throw new InvalidOperationException("At least one admin account must remain.");

            await _refreshTokenRepository.RevokeAllForUserAsync(admin.Id, admin.Role);
            await _adminRepository.DeleteAsync(admin);

            if (!string.IsNullOrWhiteSpace(admin.ProfileImageUrl))
                _fileService.DeleteFile(admin.ProfileImageUrl);

            return true;
        }
    }
}

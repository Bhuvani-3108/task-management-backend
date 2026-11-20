using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Admins.Commands.DeleteManagement
{
    public class DeleteManagementCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class DeleteManagementCommandHandler : IRequestHandler<DeleteManagementCommand, bool>
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IFileService _fileService;

        public DeleteManagementCommandHandler(
            IAdminRepository adminRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IFileService fileService)
        {
            _adminRepository = adminRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _fileService = fileService;
        }

        public async Task<bool> Handle(
            DeleteManagementCommand request,
            CancellationToken cancellationToken)
        {
            var management = await _adminRepository.GetByIdAsync(request.Id);
            if (management == null || management.Role != RoleType.Management)
                throw new KeyNotFoundException("Management profile not found.");

            await _refreshTokenRepository.RevokeAllForUserAsync(management.Id, management.Role);
            await _adminRepository.DeleteAsync(management);

            if (!string.IsNullOrWhiteSpace(management.ProfileImageUrl))
                _fileService.DeleteFile(management.ProfileImageUrl);

            return true;
        }
    }
}

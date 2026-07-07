using DigiTask.Application.Features.Auth.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.Extensions.Configuration;


namespace DigiTask.Application.Features.Auth.Commands.RefreshToken
{
    public class RefreshTokenHandler : IRequestHandler<RefreshTokenCommand, AuthResponseDto>
    {
        private readonly IRefreshTokenRepository _refreshRepo;
        private readonly IAdminRepository _adminRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly ITokenService _tokenService;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IConfiguration _configuration;

        public RefreshTokenHandler(
            IRefreshTokenRepository refreshRepo,
            IAdminRepository adminRepo,
            IEmployeeRepository employeeRepo,
            ITokenService tokenService,
            IConfiguration configuration,
            IDateTimeProvider dateTimeProvider)
        {
            _refreshRepo = refreshRepo;
            _adminRepo = adminRepo;
            _employeeRepo = employeeRepo;
            _tokenService = tokenService;
            _dateTimeProvider = dateTimeProvider;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto> Handle(
            RefreshTokenCommand request,
            CancellationToken cancellationToken)
        {
            var storedToken =
                await _refreshRepo.GetByTokenAsync(request.RefreshToken);
            var expiryMinutes = _configuration.GetValue<int>("Jwt:ExpiryMinutes");
            var refreshDays = _configuration.GetValue<int>("Jwt:RefreshToken_expiry_days");

            if (storedToken == null)
                throw new UnauthorizedAccessException("Invalid refresh token.");

            if (storedToken.IsRevoked ||
                storedToken.ExpiresAt <= _dateTimeProvider.Now)
                throw new UnauthorizedAccessException("Refresh token expired.");

            // ================= ADMIN =================

            if (storedToken.Role == RoleType.SuperAdmin)
            {
                var admin =
                    await _adminRepo.GetByIdAsync(storedToken.UserId);

                if (admin == null)
                    throw new UnauthorizedAccessException("Admin not found.");

                var newAccessToken =
                    _tokenService.GenerateAccessTokenAdmin(admin);

                var newRefreshToken =
                    _tokenService.GenerateRefreshToken();

                storedToken.IsRevoked = true;

                var newTokenEntity = new RefreshTokenEntity
                {
                    UserId = admin.Id,
                    Role = RoleType.SuperAdmin,
                    Token = newRefreshToken,
                    //ExpiresAt = _dateTimeProvider.Now.AddDays(7),
                    ExpiresAt = _dateTimeProvider.Now.AddDays(refreshDays),
                    IsRevoked = false
                };

                await _refreshRepo.AddAsync(newTokenEntity);
                await _refreshRepo.SaveChangesAsync();

                return new AuthResponseDto
                {
                    Id = admin.Id,
                    Email = admin.Email,
                    Role = admin.Role,
                    AccessToken = newAccessToken,
                    RefreshToken = newRefreshToken,
                    //ExpiresAt = _dateTimeProvider.Now.AddMinutes(30)
                    ExpiresAt = _dateTimeProvider.Now.AddMinutes(expiryMinutes)
                };
            }

            // ================= EMPLOYEE =================

            else if (storedToken.Role == RoleType.Employee)
            {
                var employee =
                    await _employeeRepo.GetByIdAsync(storedToken.UserId);

                if (employee == null)
                    throw new UnauthorizedAccessException("Employee not found.");

                if (!employee.IsActive)
                    throw new UnauthorizedAccessException("Account inactive.");

                var newAccessToken =
                    _tokenService.GenerateAccessTokenEmployee(employee);

                var newRefreshToken =
                    _tokenService.GenerateRefreshToken();

                storedToken.IsRevoked = true;

                var newTokenEntity = new RefreshTokenEntity
                {
                    UserId = employee.Id,
                    Role = employee.Role,
                    Token = newRefreshToken,
                    //ExpiresAt = _dateTimeProvider.Now.AddDays(7),
                    ExpiresAt = _dateTimeProvider.Now.AddDays(refreshDays),
                    IsRevoked = false
                };

                await _refreshRepo.AddAsync(newTokenEntity);
                await _refreshRepo.SaveChangesAsync();

                return new AuthResponseDto
                {
                    Id = employee.Id,
                    Email = employee.Email,
                    Role = employee.Role,
                    AccessToken = newAccessToken,
                    RefreshToken = newRefreshToken,
                    //ExpiresAt = _dateTimeProvider.Now.AddMinutes(30)
                    ExpiresAt = _dateTimeProvider.Now.AddMinutes(expiryMinutes)
                };
            }

            throw new UnauthorizedAccessException("Invalid token type.");
        }
    }
}
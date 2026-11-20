using DigiTask.Application.Features.Auth.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Auth.Commands.Login
{
    public class AdminHandler : IRequestHandler<AdminCommand, AuthResponseDto>
    {
        private readonly IAdminRepository _adminRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IPasswordService _passwordService;
        private readonly ITokenService _tokenService;
        private readonly IRefreshTokenRepository _refreshTokenRepo;
        private readonly IDateTimeProvider _dateTimeProvider;

        public AdminHandler(
            IAdminRepository adminRepo,
            IEmployeeRepository employeeRepo,
            IPasswordService passwordService,
            ITokenService tokenService,
            IRefreshTokenRepository refreshTokenRepo,
            IDateTimeProvider dateTimeProvider)
        {
            _adminRepo = adminRepo;
            _employeeRepo = employeeRepo;
            _passwordService = passwordService;
            _tokenService = tokenService;
            _refreshTokenRepo = refreshTokenRepo;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<AuthResponseDto> Handle(
            AdminCommand request,
            CancellationToken cancellationToken)
        {
            // ADMIN LOGIN

            var admin = await _adminRepo.GetByEmailAsync(request.Email);

            if (admin != null)
            {
                var isValid =
                    _passwordService.Verify(
                        admin.PasswordHash,
                        request.Password);

                if (!isValid)
                {
                    throw new UnauthorizedAccessException(
                        "Invalid email or password.");
                }

                var accessToken =
                    _tokenService.GenerateAccessTokenAdmin(admin);

                var refreshToken =
                    _tokenService.GenerateRefreshToken();


                await _refreshTokenRepo.AddAsync(
                    new RefreshTokenEntity
                    {
                        UserId = admin.Id,
                        Role = admin.Role,
                        Token = refreshToken,
                        ExpiresAt = _dateTimeProvider.Now.AddDays(7),
                        IsRevoked = false
                    });

                await _refreshTokenRepo.SaveChangesAsync();

                return new AuthResponseDto
                {
                    Id = admin.Id,
                    FirstName = string.IsNullOrWhiteSpace(admin.Name) ? "Admin" : admin.Name,
                    Email = admin.Email,
                    Role = admin.Role,
                    AccessToken = accessToken,
                    RefreshToken = refreshToken,
                    ExpiresAt = _dateTimeProvider.Now.AddDays(7)
                };
            }

            // EMPLOYEE LOGIN

            var employee = await _employeeRepo.GetByEmailAsync(request.Email);

            if (employee != null)
            {
                if (!employee.IsActive)
                {
                    throw new UnauthorizedAccessException(
                        "Account is inactive.");
                }

                var isValid =
                    _passwordService.Verify(
                        employee.PasswordHash,
                        request.Password);

                if (!isValid)
                {
                    throw new UnauthorizedAccessException(
                        "Invalid email or password.");
                }

                var accessToken =
                    _tokenService.GenerateAccessTokenEmployee(
                        employee);

                var refreshToken =
                    _tokenService.GenerateRefreshToken();

                await _refreshTokenRepo.AddAsync(
                    new RefreshTokenEntity
                    {
                        UserId = employee.Id,
                        Role = employee.Role,
                        Token = refreshToken,
                        ExpiresAt = _dateTimeProvider.Now.AddDays(7),
                        IsRevoked = false
                    });

                await _refreshTokenRepo.SaveChangesAsync();

                return new AuthResponseDto
                {
                    Id = employee.Id,
                    FirstName = employee.FirstName,
                    Email = employee.Email,
                    Role = employee.Role,
                    AccessToken = accessToken,
                    RefreshToken = refreshToken,
                    ExpiresAt = _dateTimeProvider.Now.AddDays(7)
                };
            }

            throw new UnauthorizedAccessException("Invalid email or password.");
        }
    }
}
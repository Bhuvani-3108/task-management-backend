using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using System.Text.RegularExpressions;

namespace DigiTask.Application.Features.Auth.Commands.ResetPassword
{
    public class ResetPasswordHandler : IRequestHandler<ResetPasswordCommand, bool>
    {
        private readonly IAdminRepository _adminRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IPasswordResetTokenRepository _resetTokenRepo;
        private readonly IRefreshTokenRepository _refreshTokenRepo;
        private readonly IPasswordService _passwordService;
        private readonly IDateTimeProvider _dateTimeProvider;

        public ResetPasswordHandler(
            IAdminRepository adminRepo,
            IEmployeeRepository employeeRepo,
            IPasswordResetTokenRepository resetTokenRepo,
            IRefreshTokenRepository refreshTokenRepo,
            IPasswordService passwordService,
            IDateTimeProvider dateTimeProvider)
        {
            _adminRepo = adminRepo;
            _employeeRepo = employeeRepo;
            _resetTokenRepo = resetTokenRepo;
            _refreshTokenRepo = refreshTokenRepo;
            _passwordService = passwordService;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<bool> Handle(
            ResetPasswordCommand request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                throw new ArgumentException("Reset token is required.");
            }

            if (string.IsNullOrWhiteSpace(request.NewPassword))
            {
                throw new ArgumentException("New password is required.");
            }

            if (request.NewPassword != request.ConfirmPassword)
            {
                throw new ArgumentException("Passwords do not match.");
            }

            if (request.NewPassword.Length < 8)
            {
                throw new ArgumentException("Password must be at least 8 characters long.");
            }

            var hasUpper = Regex.IsMatch(request.NewPassword, "[A-Z]");
            var hasLower = Regex.IsMatch(request.NewPassword, "[a-z]");
            var hasDigit = Regex.IsMatch(request.NewPassword, "[0-9]");

            if (!hasUpper || !hasLower || !hasDigit)
            {
                throw new ArgumentException("Password must contain at least one uppercase letter, one lowercase letter, and one number.");
            }

            var token = request.Token.Trim();
            var email = request.Email?.Trim().ToLowerInvariant();

            // Verify Token (with or without explicit email)
            var resetToken = !string.IsNullOrWhiteSpace(email)
                ? await _resetTokenRepo.GetValidTokenAsync(email, token, _dateTimeProvider.Now)
                : await _resetTokenRepo.GetValidTokenOnlyAsync(token, _dateTimeProvider.Now);

            if (resetToken == null)
            {
                throw new ArgumentException("This password reset link is invalid or has expired.");
            }

            var userEmail = resetToken.Email;
            var newPasswordHash = _passwordService.Hash(request.NewPassword);

            // Check if admin
            var admin = await _adminRepo.GetByEmailAsync(userEmail);
            if (admin != null)
            {
                admin.PasswordHash = newPasswordHash;
                admin.UpdatedAt = _dateTimeProvider.Now;
                await _adminRepo.UpdateAsync(admin);

                // Revoke active refresh tokens
                await _refreshTokenRepo.RevokeAllForUserAsync(admin.Id, RoleType.SuperAdmin);
            }
            else
            {
                // Check if employee
                var employee = await _employeeRepo.GetByEmailAsync(userEmail);
                if (employee == null)
                {
                    throw new ArgumentException("No account found with this email address.");
                }

                if (!employee.IsActive)
                {
                    throw new ArgumentException("This account is inactive. Please contact your administrator.");
                }

                employee.PasswordHash = newPasswordHash;
                employee.UpdatedAt = _dateTimeProvider.Now;
                await _employeeRepo.UpdateAsync(employee);

                // Revoke active refresh tokens
                await _refreshTokenRepo.RevokeAllForUserAsync(employee.Id, employee.Role);
            }

            // Mark reset token as used
            resetToken.IsUsed = true;
            await _resetTokenRepo.SaveChangesAsync();

            return true;
        }
    }
}

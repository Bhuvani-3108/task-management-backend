using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace DigiTask.Application.Features.Auth.Commands.ForgotPassword
{
    public class ForgotPasswordHandler : IRequestHandler<ForgotPasswordCommand, bool>
    {
        private readonly IAdminRepository _adminRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IPasswordResetTokenRepository _resetTokenRepo;
        private readonly IEmailService _emailService;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ForgotPasswordHandler> _logger;

        public ForgotPasswordHandler(
            IAdminRepository adminRepo,
            IEmployeeRepository employeeRepo,
            IPasswordResetTokenRepository resetTokenRepo,
            IEmailService emailService,
            IDateTimeProvider dateTimeProvider,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            ILogger<ForgotPasswordHandler> logger)
        {
            _adminRepo = adminRepo;
            _employeeRepo = employeeRepo;
            _resetTokenRepo = resetTokenRepo;
            _emailService = emailService;
            _dateTimeProvider = dateTimeProvider;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> Handle(
            ForgotPasswordCommand request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                throw new ArgumentException("Email is required.");
            }

            var email = request.Email.Trim().ToLowerInvariant();

            // Check admin first, then employee
            var admin = await _adminRepo.GetByEmailAsync(email);
            EmployeeEntity? employee = null;

            if (admin == null)
            {
                employee = await _employeeRepo.GetByEmailAsync(email);
            }

            if (admin == null && employee == null)
            {
                throw new ArgumentException("No account found with this email address.");
            }

            if (employee != null && !employee.IsActive)
            {
                throw new ArgumentException("This account is inactive. Please contact your administrator.");
            }

            var userName = admin != null
                ? "Admin"
                : (!string.IsNullOrWhiteSpace(employee!.FirstName) ? $"{employee.FirstName} {employee.LastName}".Trim() : "Team Member");

            // Generate cryptographically secure token
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

            // Invalidate prior unused tokens
            await _resetTokenRepo.InvalidateExistingTokensAsync(email);

            var resetToken = new PasswordResetTokenEntity
            {
                Email = email,
                Token = token,
                ExpiresAt = _dateTimeProvider.Now.AddMinutes(30),
                IsUsed = false,
                CreatedAt = _dateTimeProvider.Now
            };

            await _resetTokenRepo.AddAsync(resetToken);
            await _resetTokenRepo.SaveChangesAsync();

            // Build password reset link
            var encodedEmail = Uri.EscapeDataString(email);
            var encodedToken = Uri.EscapeDataString(token);
            string resetUrl;

            if (!string.IsNullOrWhiteSpace(request.ClientUri))
            {
                var separator = request.ClientUri.Contains('?') ? "&" : "?";
                resetUrl = $"{request.ClientUri}{separator}token={encodedToken}&email={encodedEmail}";
            }
            else
            {
                var origin = _httpContextAccessor.HttpContext?.Request.Headers["Origin"].FirstOrDefault();
                if (string.IsNullOrWhiteSpace(origin))
                {
                    origin = _configuration["ClientApp:BaseUrl"] ?? "http://localhost:5173";
                }
                resetUrl = $"{origin.TrimEnd('/')}/reset-password?token={encodedToken}&email={encodedEmail}";
            }

            _logger.LogInformation("Password reset link generated for {Email}: {ResetUrl}", email, resetUrl);

            try
            {
                await _emailService.SendPasswordResetLinkEmailAsync(email, userName, resetUrl, 30);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to {Email}", email);
                throw new InvalidOperationException("Failed to send password reset email. Please ensure email service is properly configured or try again later.");
            }

            return true;
        }
    }
}

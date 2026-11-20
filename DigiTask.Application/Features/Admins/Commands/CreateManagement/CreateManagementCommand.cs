using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using System.Net.Mail;

namespace DigiTask.Application.Features.Admins.Commands.CreateManagement
{
    public class CreateManagementCommand : IRequest<AdminProfileDto>
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class CreateManagementCommandHandler
        : IRequestHandler<CreateManagementCommand, AdminProfileDto>
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IPasswordService _passwordService;
        private readonly IDateTimeProvider _dateTimeProvider;

        public CreateManagementCommandHandler(
            IAdminRepository adminRepository,
            IEmployeeRepository employeeRepository,
            IPasswordService passwordService,
            IDateTimeProvider dateTimeProvider)
        {
            _adminRepository = adminRepository;
            _employeeRepository = employeeRepository;
            _passwordService = passwordService;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<AdminProfileDto> Handle(
            CreateManagementCommand request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ArgumentException("Name is required.");
            if (string.IsNullOrWhiteSpace(request.Email))
                throw new ArgumentException("Email is required.");
            var name = request.Name.Trim();
            var email = request.Email.Trim().ToLowerInvariant();
            if (name.Length > 200)
                throw new ArgumentException("Name must be at most 200 characters.");
            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Invalid email address.");
            }

            ValidatePassword(request.Password, request.ConfirmPassword);

            if (await _adminRepository.GetByEmailAsync(email) != null ||
                await _employeeRepository.GetByEmailAsync(email) != null)
                throw new InvalidOperationException("Email already exists.");

            var admin = new AdminEntity
            {
                Name = name,
                Email = email,
                PasswordHash = _passwordService.Hash(request.Password),
                Role = RoleType.Management,
                CreatedAt = _dateTimeProvider.Now
            };

            await _adminRepository.CreateAsync(admin);

            return new AdminProfileDto
            {
                Id = admin.Id,
                Name = admin.Name,
                Email = admin.Email,
                Role = admin.Role
            };
        }

        private static void ValidatePassword(string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password is required.");
            if (password != confirmPassword)
                throw new ArgumentException("Password and Confirm Password do not match.");
            if (password.Length < 8 ||
                !password.Any(char.IsUpper) ||
                !password.Any(char.IsLower) ||
                !password.Any(char.IsDigit) ||
                !password.Any(ch => !char.IsLetterOrDigit(ch)))
                throw new ArgumentException(
                    "Password must be at least 8 characters and include uppercase, lowercase, a number, and a special character.");
        }
    }
}

using DigiTask.Application.DTOs;
using DigiTask.Application.Common.Validation;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;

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
            var (name, email) = AdminValidation.Validate(
                request.Name,
                request.Email);

            AdminValidation.ValidatePassword(
                request.Password,
                request.ConfirmPassword);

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

    }
}

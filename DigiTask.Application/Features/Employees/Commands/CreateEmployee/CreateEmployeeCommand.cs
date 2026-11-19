
    using DigiTask.Application.DTOs;
    using DigiTask.Application.Interfaces;
    using DigiTask.Core.Entities;
    using DigiTask.Core.Enum;
    using MediatR;
    using System.Net.Mail;
    using DigiTask.Application.Common.Validation;


    namespace DigiTask.Application.Features.Employees.Commands.CreateEmployee
    {
        public class CreateEmployeeCommand : IRequest<EmployeeDto>
        {
            public string FirstName { get; set; } = string.Empty;

            public string LastName { get; set; } = string.Empty;

            public string Email { get; set; } = string.Empty;

            public string Password { get; set; } = string.Empty;

            public string ConfirmPassword { get; set; } = string.Empty;

            public string Designation { get; set; } = string.Empty;

            public int Department { get; set; }

            public RoleType Role { get; set; }

            public bool IsActive { get; set; } = false;
        }

        public class CreateEmployeeCommandHandler
            : IRequestHandler<CreateEmployeeCommand, EmployeeDto>
        {
            private readonly IEmployeeRepository _employeeRepository;
            private readonly IPasswordService _passwordService;
            private readonly IDateTimeProvider _dateTimeProvider;
            private readonly IAdminRepository _adminRepository;

            public CreateEmployeeCommandHandler(
                IEmployeeRepository employeeRepository,
                IPasswordService passwordService,
                IAdminRepository adminRepository,
                IDateTimeProvider dateTimeProvider)
            {
                _employeeRepository = employeeRepository;
                _passwordService = passwordService;
                _dateTimeProvider = dateTimeProvider;
                _adminRepository = adminRepository;
            }

            public async Task<EmployeeDto> Handle(
                CreateEmployeeCommand request,
                CancellationToken cancellationToken)
            {
                EmployeeValidation.Validate(request);

                var existingEmployee =
                    await _employeeRepository.GetByEmailAsync(
                        request.Email.Trim().ToLower());

                if (existingEmployee is not null)
                    throw new InvalidOperationException("Employee already exists.");

                var existingAdmin = await _adminRepository.GetByEmailAsync(request.Email);

                if (existingAdmin != null)
                {
                    throw new InvalidOperationException("Email already exists.");
                }

                var employee = new EmployeeEntity
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    Email = request.Email.Trim().ToLower(),
                    Designation = request.Designation.Trim(),
                    Department = (DepartmentType)request.Department,
                    Role = request.Role,
                    PasswordHash = _passwordService.Hash(request.Password),
                    IsActive = true,
                    CreatedAt = _dateTimeProvider.Now
                };

                await _employeeRepository.CreateAsync(employee);

                return new EmployeeDto
                {
                    Id = employee.Id,
                    FirstName = employee.FirstName,
                    LastName = employee.LastName,
                    Email = employee.Email,
                    Designation = employee.Designation,
                    Department = employee.Department,
                    Role = employee.Role,
                    CreatedAt = employee.CreatedAt,
                    IsActive = employee.IsActive

                };
            }
        }
    }
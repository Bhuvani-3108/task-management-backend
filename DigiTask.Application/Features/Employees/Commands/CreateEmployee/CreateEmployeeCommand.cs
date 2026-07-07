
//using DigiTask.Application.DTOs;
//using DigiTask.Application.Interfaces;
//using DigiTask.Core.Entities;
//using DigiTask.Core.Enum;
//using MediatR;
//using System.Net.Mail;

//namespace DigiTask.Application.Features.Employees.Commands.CreateEmployee
//{
//    public class CreateEmployeeCommand : IRequest<EmployeeDto>
//    {
//        public string FirstName { get; set; } = string.Empty;

//        public string LastName { get; set; } = string.Empty;

//        public string Email { get; set; } = string.Empty;

//        public string Password { get; set; } = string.Empty;

//        public string ConfirmPassword { get; set; } = string.Empty;

//        public DesignationType Designation { get; set; }

//        public DepartmentType Department { get; set; }

//        public RoleType Role { get; set; }

//        public bool IsActive { get; set; } = false;
//    }

//    public class CreateEmployeeCommandHandler
//        : IRequestHandler<CreateEmployeeCommand, EmployeeDto>
//    {
//        private readonly IEmployeeRepository _employeeRepository;
//        private readonly IPasswordService _passwordService;
//        private readonly IDateTimeProvider _dateTimeProvider;


//        public CreateEmployeeCommandHandler(
//            IEmployeeRepository employeeRepository,
//            IPasswordService passwordService, IDateTimeProvider dateTimeProvider)
//        {
//            _employeeRepository = employeeRepository;
//            _passwordService = passwordService;
//            _dateTimeProvider = dateTimeProvider;
//        }

//        public async Task<EmployeeDto> Handle(
//            CreateEmployeeCommand request,
//            CancellationToken cancellationToken)
//        {
//            if (request.Role == RoleType.SuperAdmin)
//            {
//                throw new UnauthorizedAccessException(
//                    "SuperAdmin cannot be created.");
//            }

//            if (string.IsNullOrWhiteSpace(request.FirstName))
//            {
//                throw new ArgumentException(
//                    "First Name is required.");
//            }

//            if (string.IsNullOrWhiteSpace(request.LastName))
//            {
//                throw new ArgumentException(
//                    "Last Name is required.");
//            }

//            if (string.IsNullOrWhiteSpace(request.Email))
//            {
//                throw new ArgumentException(
//                    "Email is required.");
//            }

//            try
//            {
//                var email = new MailAddress(request.Email);
//            }
//            catch
//            {
//                throw new ArgumentException(
//                    "Invalid email address.");
//            }

//            if (string.IsNullOrWhiteSpace(request.Password))
//            {
//                throw new ArgumentException(
//                    "Password is required.");
//            }

//            if (request.Password != request.ConfirmPassword)
//            {
//                throw new ArgumentException(
//                    "Password and Confirm Password do not match.");
//            }

//            if (request.Password.Length < 8)
//            {
//                throw new ArgumentException(
//                    "Password must contain at least 8 characters.");
//            }

//            if (!request.Password.Any(char.IsUpper))
//            {
//                throw new ArgumentException(
//                    "Password must contain at least one uppercase letter.");
//            }

//            if (!request.Password.Any(char.IsLower))
//            {
//                throw new ArgumentException(
//                    "Password must contain at least one lowercase letter.");
//            }

//            if (!request.Password.Any(char.IsDigit))
//            {
//                throw new ArgumentException(
//                    "Password must contain at least one number.");
//            }

//            if (!Enum.IsDefined(typeof(DesignationType), request.Designation))
//            {
//                throw new ArgumentException(
//                    "Invalid designation.");
//            }

//            if (!Enum.IsDefined(typeof(DepartmentType), request.Department))
//            {
//                throw new ArgumentException(
//                    "Invalid department.");
//            }

//            var existingEmployee =
//                await _employeeRepository.GetByEmailAsync(
//                    request.Email.Trim().ToLower());

//            if (existingEmployee is not null)
//            {
//                throw new InvalidOperationException(
//                    "Employee already exists.");
//            }

//            var employee = new EmployeeEntity
//            {
//                FirstName = request.FirstName.Trim(),
//                LastName = request.LastName.Trim(),
//                Email = request.Email.Trim().ToLower(),
//                Designation = request.Designation,
//                Department = request.Department,
//                Role = request.Role,
//                PasswordHash = _passwordService.Hash(request.Password),
//                IsActive = true,
//                CreatedAt = _dateTimeProvider.Now

//            };

//            await _employeeRepository.CreateAsync(employee);

//            return new EmployeeDto
//            {
//                FirstName = employee.FirstName,
//                LastName = employee.LastName,
//                Email = employee.Email,
//                Designation = employee.Designation,
//                Department = employee.Department,
//                Role = employee.Role,
//                CreatedAt = employee.CreatedAt
//            };
//        }
//    }
//}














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

        public DesignationType Designation { get; set; }

        public DepartmentType Department { get; set; }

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
                Designation = request.Designation,
                Department = request.Department,
                Role = request.Role,
                PasswordHash = _passwordService.Hash(request.Password),
                IsActive = true,
                CreatedAt = _dateTimeProvider.Now
            };

            await _employeeRepository.CreateAsync(employee);

            return new EmployeeDto
            {
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                Designation = employee.Designation,
                Department = employee.Department,
                Role = employee.Role,
                CreatedAt = employee.CreatedAt
            };
        }
    }
}
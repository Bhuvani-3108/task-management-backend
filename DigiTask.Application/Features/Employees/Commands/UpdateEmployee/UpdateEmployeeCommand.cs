
using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace DigiTask.Application.Features.Employees.Commands.UpdateEmployee
{
    public class UpdateEmployeeCommand : IRequest<UpdateEmployeeDto>
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string Designation { get; set; } = string.Empty;
        public int Department { get; set; }
        public bool? IsActive { get; set; }
        public GenderType? Gender { get; set; }
        public RoleType Role { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public IFormFile? ProfileImage { get; set; }
        public bool RemoveProfileImage { get; set; }


        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }
    }

    public class UpdateEmployeeCommandHandler
        : IRequestHandler<UpdateEmployeeCommand, UpdateEmployeeDto>
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IAdminRepository _adminRepository;
        private readonly IFileService _fileService;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IPasswordService _passwordService;

        public UpdateEmployeeCommandHandler(
            IEmployeeRepository employeeRepository,
            IAdminRepository adminRepository,
            IFileService fileService,
            IDateTimeProvider dateTimeProvider,
            IPasswordService passwordService)
        {

            _employeeRepository = employeeRepository;
            _adminRepository = adminRepository;
            _fileService = fileService;
            _dateTimeProvider = dateTimeProvider;
            _passwordService = passwordService;
        }

        public async Task<UpdateEmployeeDto> Handle(
            UpdateEmployeeCommand request,
            CancellationToken cancellationToken)
        {
            var employee = await _employeeRepository.GetByIdAsync(request.Id);

            if (employee is null)
                throw new KeyNotFoundException("Employee not found.");


            if (!string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                !string.IsNullOrWhiteSpace(request.NewPassword) ||
                !string.IsNullOrWhiteSpace(request.ConfirmPassword))
            {
                if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                    throw new ArgumentException("Current password is required.");

                if (string.IsNullOrWhiteSpace(request.NewPassword))
                    throw new ArgumentException("New password is required.");

                if (string.IsNullOrWhiteSpace(request.ConfirmPassword))
                    throw new ArgumentException("Confirm password is required.");

                EmployeeValidation.ValidatePassword(
                    request.NewPassword,
                    request.ConfirmPassword);

                if (request.CurrentPassword == request.NewPassword)
                    throw new ArgumentException(
                        "New password cannot be the same as the current password.");

                var isCurrentPasswordValid = _passwordService.Verify(
                    employee.PasswordHash,
                    request.CurrentPassword);

                if (!isCurrentPasswordValid)
                    throw new UnauthorizedAccessException(
                        "Current password is incorrect.");

                employee.PasswordHash =
                    _passwordService.Hash(request.NewPassword);
            }



            //EmployeeValidation.Validate(request);
            //EmployeeValidation.ValidateImageFile(request.ProfileImage);

            //if (request.ProfileImage != null)
            //{
            //    if (!string.IsNullOrWhiteSpace(employee.ProfileImageUrl))
            //    {
            //        _fileService.DeleteFile(employee.ProfileImageUrl);
            //    }

            //    employee.ProfileImageUrl = await _fileService.UploadFileAsync(
            //        request.ProfileImage,
            //        "employees");
            //}
            EmployeeValidation.Validate(request);
            EmployeeValidation.ValidateImageFile(request.ProfileImage);

            if (request.RemoveProfileImage)
            {
                if (!string.IsNullOrWhiteSpace(employee.ProfileImageUrl))
                {
                    _fileService.DeleteFile(employee.ProfileImageUrl);
                    employee.ProfileImageUrl = null;
                }
            }
            else if (request.ProfileImage != null)
            {
                if (!string.IsNullOrWhiteSpace(employee.ProfileImageUrl))
                {
                    _fileService.DeleteFile(employee.ProfileImageUrl);
                }

                employee.ProfileImageUrl = await _fileService.UploadFileAsync(
                    request.ProfileImage,
                    "employees");
            }

            employee.FirstName = request.FirstName.Trim();
            employee.LastName = request.LastName?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var targetEmail = request.Email.Trim().ToLowerInvariant();
                if (!string.Equals(employee.Email, targetEmail, StringComparison.OrdinalIgnoreCase))
                {
                    var existingEmployee = await _employeeRepository.GetByEmailAsync(targetEmail);
                    if (existingEmployee != null && existingEmployee.Id != employee.Id)
                    {
                        throw new InvalidOperationException("Email already exists.");
                    }

                    var existingAdmin = await _adminRepository.GetByEmailAsync(targetEmail);
                    if (existingAdmin != null)
                    {
                        throw new InvalidOperationException("Email already exists.");
                    }

                    employee.Email = targetEmail;
                }
            }

            employee.Designation = request.Designation.Trim();
            employee.Department = (DepartmentType)request.Department;
            if (request.IsActive.HasValue)
                employee.IsActive = request.IsActive.Value;
            employee.Gender = request.Gender;
            employee.Role = request.Role;
            employee.PhoneNumber = request.PhoneNumber.Trim();
            employee.UpdatedAt = _dateTimeProvider.Now;
            await _employeeRepository.UpdateAsync(employee);

            return new UpdateEmployeeDto
            {
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                Designation = employee.Designation,
                Department = employee.Department,
                IsActive = employee.IsActive,
                Gender = employee.Gender,
                Role = employee.Role,
                ProfileImageUrl = employee.ProfileImageUrl,
                PhoneNumber = employee.PhoneNumber,
                UpdatedAt = employee.UpdatedAt
            };
        }
    }
}

//using DigiTask.Application.DTOs;
//using DigiTask.Application.Interfaces;
//using DigiTask.Core.Enum;
//using MediatR;
//using Microsoft.AspNetCore.Http;
//using System.Text.Json.Serialization;
//using Microsoft.AspNetCore.Mvc.ModelBinding;


//namespace DigiTask.Application.Features.Employees.Commands.UpdateEmployee
//{
//    public class UpdateEmployeeCommand : IRequest<UpdateEmployeeDto>
//    {

//        public int Id { get; set; }

//        public string FirstName { get; set; } = string.Empty;

//        public string LastName { get; set; } = string.Empty;

//        public DesignationType Designation { get; set; }

//        public DepartmentType Department { get; set; }

//        public GenderType Gender { get; set; }

//        public RoleType Role { get; set; }

//        public string PhoneNumber { get; set; } = string.Empty;

//        public IFormFile? ProfileImage { get; set; }
//    }

//    public class UpdateEmployeeCommandHandler
//        : IRequestHandler<UpdateEmployeeCommand, UpdateEmployeeDto>
//    {
//        private readonly IEmployeeRepository _employeeRepository;
//        private readonly IFileService _fileService;
//        private readonly IDateTimeProvider _dateTimeProvider;


//        public UpdateEmployeeCommandHandler(
//            IEmployeeRepository employeeRepository,
//            IFileService fileService, IDateTimeProvider dateTimeProvider)
//        {
//            _employeeRepository = employeeRepository;
//            _fileService = fileService;
//            _dateTimeProvider = dateTimeProvider;

//        }

//        public async Task<UpdateEmployeeDto> Handle(
//            UpdateEmployeeCommand request,
//            CancellationToken cancellationToken)
//        {
//            var employee =
//                await _employeeRepository.GetByIdAsync(request.Id);

//            if (employee is null)
//                throw new KeyNotFoundException(
//                    "Employee not found.");


//            if (request.Role == RoleType.SuperAdmin)
//                throw new UnauthorizedAccessException(
//                    "SuperAdmin cannot be assigned.");

//            if (string.IsNullOrWhiteSpace(request.FirstName))
//                throw new ArgumentException(
//                    "First Name is required.");

//            if (string.IsNullOrWhiteSpace(request.LastName))
//                throw new ArgumentException(
//                    "Last Name is required.");

//            if (!Enum.IsDefined(
//                    typeof(DesignationType),
//                    request.Designation))
//            {
//                throw new ArgumentException(
//                    "Invalid designation.");
//            }

//            if (!Enum.IsDefined(
//                    typeof(DepartmentType),
//                    request.Department))
//            {
//                throw new ArgumentException(
//                    "Invalid department.");
//            }
//            if (!Enum.IsDefined(typeof(GenderType),request.Gender))
//            {
//                throw new ArgumentException(
//                    "Invalid gender.");
//            }

//            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
//                throw new ArgumentException(
//                    "Phone Number is required.");

//            if (request.PhoneNumber.Length != 10)
//                throw new ArgumentException(
//                    "Phone Number must be 10 digits.");

//            if (request.ProfileImage != null)
//            {
//                var allowedExtensions =
//                    new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

//                var extension =
//                    Path.GetExtension(request.ProfileImage.FileName)
//                        .ToLower();

//                if (!allowedExtensions.Contains(extension))
//                {
//                    throw new ArgumentException(
//                        "Only image files are allowed.");
//                }

//                if (request.ProfileImage.Length > 2 * 1024 * 1024)
//                {
//                    throw new ArgumentException(
//                        "Image size must be less than 2 MB.");
//                }

//                employee.ProfileImageUrl =
//                    await _fileService.UploadFileAsync(
//                        request.ProfileImage,
//                        "employees");
//            }

//            employee.FirstName =
//                request.FirstName.Trim();

//            employee.LastName =
//                request.LastName.Trim();

//            employee.Designation =request.Designation;

//            employee.Department =request.Department;

//            employee.Role =request.Role;

//            employee.PhoneNumber =request.PhoneNumber.Trim();

//            employee.Gender =request.Gender;

//            employee.UpdatedAt = _dateTimeProvider.Now;

//            await _employeeRepository.UpdateAsync(employee);


//            return new UpdateEmployeeDto
//            {
//                FirstName = employee.FirstName,
//                LastName = employee.LastName,
//                Designation = employee.Designation,
//                Department = employee.Department,
//                Gender = employee.Gender,
//                Role = employee.Role,
//                ProfileImageUrl = employee.ProfileImageUrl,
//                PhoneNumber = employee.PhoneNumber,
//                UpdatedAt=employee.UpdatedAt
//            };
//        }
//    }
//}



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
        public string LastName { get; set; } = string.Empty;
        public DesignationType Designation { get; set; }
        public DepartmentType Department { get; set; }
        public GenderType Gender { get; set; }
        public RoleType Role { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public IFormFile? ProfileImage { get; set; }
    }

    public class UpdateEmployeeCommandHandler
        : IRequestHandler<UpdateEmployeeCommand, UpdateEmployeeDto>
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IFileService _fileService;
        private readonly IDateTimeProvider _dateTimeProvider;

        public UpdateEmployeeCommandHandler(
            IEmployeeRepository employeeRepository,
            IFileService fileService,
            IDateTimeProvider dateTimeProvider)
        {
            _employeeRepository = employeeRepository;
            _fileService = fileService;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<UpdateEmployeeDto> Handle(
            UpdateEmployeeCommand request,
            CancellationToken cancellationToken)
        {
            var employee = await _employeeRepository.GetByIdAsync(request.Id);

            if (employee is null)
                throw new KeyNotFoundException("Employee not found.");

            EmployeeValidation.Validate(request);
            EmployeeValidation.ValidateImageFile(request.ProfileImage);

            if (request.ProfileImage != null)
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
            employee.LastName = request.LastName.Trim();
            employee.Designation = request.Designation;
            employee.Department = request.Department;
            employee.Gender = request.Gender;
            employee.Role = request.Role;
            employee.PhoneNumber = request.PhoneNumber.Trim();
            employee.UpdatedAt = _dateTimeProvider.Now;
            await _employeeRepository.UpdateAsync(employee);

            return new UpdateEmployeeDto
            {
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Designation = employee.Designation,
                Department = employee.Department,
                Gender = employee.Gender,
                Role = employee.Role,
                ProfileImageUrl = employee.ProfileImageUrl,
                PhoneNumber = employee.PhoneNumber,
                UpdatedAt = employee.UpdatedAt
            };
        }
    }
}
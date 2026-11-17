
using DigiTask.Application.Features.Employees.Commands.CreateEmployee;
using DigiTask.Application.Features.Employees.Commands.UpdateEmployee;
using DigiTask.Core.Enum;
using DigiTask.Core.Mappings;
using Microsoft.AspNetCore.Http;
using System.Net.Mail;

namespace DigiTask.Application.Common.Validation
{
    public static class EmployeeValidation
    {
      
        public static void Validate(CreateEmployeeCommand request)
        {
            ValidateCommon(request.FirstName);

            ValidateEmail(request.Email);

            ValidatePassword(request.Password, request.ConfirmPassword);

            ValidateEnums(request.Designation, request.Department);

            ValidateSuperAdmin(request.Role, "created");

            ValidateBusinessRule(request.Department, request.Designation);
        }

        public static void Validate(UpdateEmployeeCommand request)
        {
            ValidateCommon(request.FirstName);

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                ValidateEmail(request.Email);
            }

            ValidatePhone(request.PhoneNumber);

            ValidateEnums(request.Designation, request.Department, request.Gender);

            ValidateSuperAdmin(request.Role, "assigned");

            ValidateBusinessRule(request.Department, request.Designation);
        }

        private static void ValidateSuperAdmin(RoleType role, string context)
        {
            if (role == RoleType.SuperAdmin)
            {
                throw new UnauthorizedAccessException(
                    $"SuperAdmin cannot be {context}.");
            }
        }

        private static void ValidateCommon(string firstName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                throw new ArgumentException("First Name is required.");

        }

        private static void ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.");

            try
            {
                _ = new MailAddress(email);
            }
            catch
            {
                throw new ArgumentException("Invalid email address.");
            }
        }

        public static void ValidatePassword(string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password is required.");

            if (password != confirmPassword)
                throw new ArgumentException("Password and Confirm Password do not match.");

            if (password.Length < 8)
                throw new ArgumentException("Password must be at least 8 characters.");

            if (!password.Any(char.IsUpper))
                throw new ArgumentException("Password must contain uppercase letter.");

            if (!password.Any(char.IsLower))
                throw new ArgumentException("Password must contain lowercase letter.");

            if (!password.Any(char.IsDigit))
                throw new ArgumentException("Password must contain number.");

            if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
                throw new ArgumentException(
                    "Password must contain special character.");
        }

  
        private static void ValidatePhone(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new ArgumentException("Phone Number is required.");

            if (!phoneNumber.All(char.IsDigit))
                throw new ArgumentException("Phone Number must contain only digits.");

            if (phoneNumber.Length != 10)
                throw new ArgumentException("Phone Number must be 10 digits.");
        }
        private static void ValidateEnums(
            DesignationType designation,
            DepartmentType department,
            GenderType? gender = null)
        {
            if (!Enum.IsDefined(typeof(DesignationType), designation))
                throw new ArgumentException("Invalid designation.");

            if ((int)department <= 0)
                throw new ArgumentException("Invalid department.");

            if (gender.HasValue &&
                !Enum.IsDefined(typeof(GenderType), gender.Value))
            {
                throw new ArgumentException("Invalid gender.");
            }
        }

        private static void ValidateBusinessRule(
            DepartmentType department,
            DesignationType designation)
        {
            if (DepartmentDesignationMapping.Mapping.TryGetValue(department, out var designations))
            {
                if (!designations.Contains(designation))
                {
                    throw new ArgumentException("Invalid Department and Designation combination.");
                }
            }
        }

        public static void ValidateImageFile(IFormFile? file)
        {
            if (file == null) return;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                throw new ArgumentException("Only image files are allowed.");

            if (file.Length > 2 * 1024 * 1024)
                throw new ArgumentException("Image size must be less than 2 MB.");
        }
    }
}
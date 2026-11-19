
using DigiTask.Core.Enum;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.DTOs
{
    public class EmployeeDto
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;

        public DepartmentType Department { get; set; }

        public RoleType Role { get; set; }

        public GenderType? Gender { get; set; }
        public DateTime CreatedAt { get; set; }

        public string? ProfileImageUrl { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }

    public class CreateEmployeeDto
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;

        public DepartmentType Department { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool IsAvailable { get; set; }

        public RoleType Role { get; set; }
       
    }

    public class UpdateEmployeeDto
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;

        public DepartmentType Department { get; set; }

        public bool IsActive { get; set; }

        public GenderType? Gender { get; set; }

        public RoleType Role { get; set; }
        public DateTime UpdatedAt { get; set; }

        public string? ProfileImageUrl { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class UpdateEmployeeStatusRequest
    {
        public bool IsActive { get; set; }
    }
}
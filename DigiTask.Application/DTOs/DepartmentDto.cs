using System;

namespace DigiTask.Application.DTOs
{
    public class DepartmentDto
    {
        public int Id { get; set; }

        public string DepartmentName { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateDepartmentDto
    {
        public string DepartmentName { get; set; } = string.Empty;
    }

    public class UpdateDepartmentDto
    {
        public string DepartmentName { get; set; } = string.Empty;

        public bool? IsActive { get; set; }
    }

    public class DepartmentDropdownDto
    {
        public int Value { get; set; }

        public string Label { get; set; } = string.Empty;
    }
}


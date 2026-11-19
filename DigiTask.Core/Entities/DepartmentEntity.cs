using System;

namespace DigiTask.Core.Entities
{
    public class DepartmentEntity
    {
        public int Id { get; set; }

        public string DepartmentName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}


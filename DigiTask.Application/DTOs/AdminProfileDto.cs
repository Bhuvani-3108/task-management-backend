using DigiTask.Core.Enum;

namespace DigiTask.Application.DTOs
{
    public class AdminProfileDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public RoleType Role { get; set; }
    }
}

namespace DigiTask.Application.DTOs
{
    public class RoleSummaryDto
    {
        public string RoleName { get; set; } = string.Empty;

        //public string RoleType { get; set; } = string.Empty;

        public int UserCount { get; set; }
    }
}
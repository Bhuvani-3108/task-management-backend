namespace DigiTask.Application.DTOs
{
    public class RolePermissionPreviewDto
    {
        public string Permission { get; set; } = string.Empty;

        public bool SuperAdmin { get; set; }

        public bool TeamLead { get; set; }

        public bool Employee { get; set; }

        public bool Management { get; set; }
    }
}
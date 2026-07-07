namespace DigiTask.Core.Entities
{
    public class PermissionEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<RolePermissionEntity> RolePermissions
            = new List<RolePermissionEntity>();
    }
}
namespace DigiTask.Core.Enum
{
    public static class RoleTypeExtensions
    {
        public static bool IsAdministrator(this RoleType role)
        {
            return role is RoleType.SuperAdmin or RoleType.Management;
        }
    }
}

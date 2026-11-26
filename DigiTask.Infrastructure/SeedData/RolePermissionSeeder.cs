using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Data.Seed
{
    public static class RolePermissionSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            var permissionIds = await context.Permissions
                .Select(permission => permission.Id)
                .ToListAsync();

            foreach (var permissionId in permissionIds)
            {
                var exists = await context.RolePermissions.AnyAsync(
                    rp => rp.Role == RoleType.SuperAdmin &&
                          rp.PermissionId == permissionId);

                if (!exists)
                {
                    context.RolePermissions.Add(new RolePermissionEntity
                    {
                        Role = RoleType.SuperAdmin,
                        PermissionId = permissionId
                    });
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
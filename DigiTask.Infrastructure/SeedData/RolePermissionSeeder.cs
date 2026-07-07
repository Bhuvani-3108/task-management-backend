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
            if (await context.RolePermissions.AnyAsync())
                return;

            var rolePermissions = Enumerable.Range(1, 13)
                .Select(permissionId => new RolePermissionEntity
                {
                    Role = RoleType.SuperAdmin,
                    PermissionId = permissionId
                })
                .ToList();

            await context.RolePermissions.AddRangeAsync(rolePermissions);
            await context.SaveChangesAsync();
        }
    }
}
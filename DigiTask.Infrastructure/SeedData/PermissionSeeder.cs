using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Data.Seed
{
    public static class PermissionSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            var permissions = new Dictionary<int, string>
            {
                [1] = "View Dashboard",
                [2] = "Create Team",
                [3] = "View Team",
                [4] = "Edit Team",
                [5] = "Delete Team",
                [6] = "Create Task",
                [7] = "View Task",
                [8] = "Edit Task",
                [9] = "Delete Task",
                [10] = "View Notification",
                [11] = "Manage Profile",
                [12] = "View Roles and Permission",
                [13] = "Manage Roles and Permission",
                [14] = "Create Management",
                [15] = "Edit Management",
                [16] = "View Management",
                [17] = "Delete Management"
            };

            foreach (var permission in permissions)
            {
                var existing = await context.Permissions
                    .FirstOrDefaultAsync(p => p.Id == permission.Key);

                if (existing == null)
                {
                    context.Permissions.Add(new PermissionEntity
                    {
                        Id = permission.Key,
                        Name = permission.Value
                    });
                }
                else if (!string.Equals(
                    existing.Name,
                    permission.Value,
                    StringComparison.OrdinalIgnoreCase))
                {
                    existing.Name = permission.Value;
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
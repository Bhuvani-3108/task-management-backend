using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Data.Seed
{
    public static class PermissionSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            if (await context.Permissions.AnyAsync())
                return;

            var permissions = new List<PermissionEntity>
            {
                new() { Id = 1, Name = "View Dashboard" },
                new() { Id = 2, Name = "Create Team" },
                new() { Id = 3, Name = "View Team" },
                new() { Id = 4, Name = "Edit Team" },
                new() { Id = 5, Name = "Delete Team" },
                new() { Id = 6, Name = "Create Task" },
                new() { Id = 7, Name = "View Task" },
                new() { Id = 8, Name = "Edit Task" },
                new() { Id = 9, Name = "Delete Task" },
                new() { Id = 10, Name = "View Notification" },
                new() { Id = 11, Name = "Manage Profile" },
                new() { Id = 12, Name = "View Roles and Permission" },
                new() { Id = 13, Name = "Manage Roles and Permission" }
            };

            await context.Permissions.AddRangeAsync(permissions);
            await context.SaveChangesAsync();
        }
    }
}
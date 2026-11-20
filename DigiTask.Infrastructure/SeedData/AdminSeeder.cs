using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DigiTask.Infrastructure.SeedData
{
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var passwordService = serviceProvider.GetRequiredService<IPasswordService>();
            var logger = serviceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("AdminSeeder");

            if (!await context.Admins.AnyAsync())
            {
                var defaultAdmin = new AdminEntity
                {
                    Name = "Admin",
                    Email = "admin@digitask.com",
                    PasswordHash = passwordService.Hash("Admin@123"),
                    Role = RoleType.SuperAdmin,
                    CreatedAt = DateTime.UtcNow
                };

                await context.Admins.AddAsync(defaultAdmin);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Default SuperAdmin created successfully.");
            }
            else
            {
                logger.LogInformation("ℹ️ SuperAdmin already exists. Skipping seeding.");
            }
        }
    }
}
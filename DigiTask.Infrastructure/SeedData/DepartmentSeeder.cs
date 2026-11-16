using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.SeedData
{
    public static class DepartmentSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            if (!await context.Departments.AnyAsync())
            {
                var defaultDepartments = new List<DepartmentEntity>
                {
                    new() { Id = 1, DepartmentName = "Software Development", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = 2, DepartmentName = "Creative Team", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = 3, DepartmentName = "Digital Marketing", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = 4, DepartmentName = "Sales & Marketing", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = 5, DepartmentName = "Accounts", IsActive = true, CreatedAt = DateTime.UtcNow }
                };

                await context.Departments.AddRangeAsync(defaultDepartments);
                await context.SaveChangesAsync();

                Console.WriteLine("✅ Default departments seeded.");
            }
        }
    }
}


using System;
using System.Linq;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.SeedData
{
    public static class DefaultRoleSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            if (!await context.Roles.AnyAsync())
            {
                var roles = Enum.GetValues(typeof(RoleType))
                    .Cast<RoleType>()
                    .Select(r => new RoleEntity
                    {
                        Id = (int)r,
                        Name = r.ToString().ToUpper()
                    })
                    .ToList();

                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();

                Console.WriteLine("✅ Default roles seeded from enum.");
            }
        }
    }
}
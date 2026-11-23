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
            foreach (var role in Enum.GetValues<RoleType>())
            {
                var roleId = (int)role;
                var existingRole = await context.Roles
                    .FirstOrDefaultAsync(r => r.Id == roleId);

                if (existingRole == null)
                {
                    context.Roles.Add(new RoleEntity
                    {
                        Id = roleId,
                        Name = role.ToString().ToUpperInvariant()
                    });
                }
                else if (!string.Equals(
                    existingRole.Name,
                    role.ToString().ToUpperInvariant(),
                    StringComparison.OrdinalIgnoreCase))
                {
                    existingRole.Name = role.ToString().ToUpperInvariant();
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
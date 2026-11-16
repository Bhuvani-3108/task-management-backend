using DigiTask.Infrastructure.Data;
using DigiTask.Infrastructure.Data.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace DigiTask.Infrastructure.SeedData
{
    public static class ApplicationDbContextSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();

            await DefaultRoleSeeder.SeedAsync(context);

            await DepartmentSeeder.SeedAsync(context);

            await PermissionSeeder.SeedAsync(context);

            await RolePermissionSeeder.SeedAsync(context);

            await AdminSeeder.SeedAsync(services);
        }
    }
}
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class RolePermissionRepository
        : IRolePermissionRepository
    {
        private readonly ApplicationDbContext _context;

        public RolePermissionRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<RolePermissionEntity>>
            GetByRoleAsync(RoleType role)
        {
            return await _context.RolePermissions
                .Include(x => x.Permission)
                .Where(x => x.Role == role)
                .ToListAsync();
        }

        public async Task<List<RolePermissionEntity>>
            GetAllAsync()
        {
            return await _context.RolePermissions
                .Include(x => x.Permission)
                .ToListAsync();
        }

        public async Task DeleteByRoleAsync(RoleType role)
        {
            var records = await _context.RolePermissions
                .Where(x => x.Role == role)
                .ToListAsync();

            _context.RolePermissions.RemoveRange(records);

            await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(
            List<RolePermissionEntity> permissions)
        {
            await _context.RolePermissions
                .AddRangeAsync(permissions);

            await _context.SaveChangesAsync();
        }


        public async Task<bool> HasPermissionAsync(
    RoleType role,
    string permission)
        {
            return await _context.RolePermissions
                .Include(rp => rp.Permission)
                .AnyAsync(rp =>
                    rp.Role == role &&
                    rp.Permission.Name == permission);
        }
    }
}
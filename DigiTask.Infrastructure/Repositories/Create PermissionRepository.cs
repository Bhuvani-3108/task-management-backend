using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class PermissionRepository : IPermissionRepository
    {
        private readonly ApplicationDbContext _context;

        public PermissionRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<PermissionEntity>> GetAllAsync()
        {
            return await _context.Permissions
                .OrderBy(x => x.Id)
                .ToListAsync();
        }
    }
}
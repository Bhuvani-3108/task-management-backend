using DigiTask.Core.Entities;
using Microsoft.EntityFrameworkCore;
using DigiTask.Application.Interfaces;
using DigiTask.Infrastructure.Data;
using System;
using System.Threading.Tasks;

namespace DigiTask.Infrastructure.Repositories
{
    public class RoleRepository(ApplicationDbContext context) : IRoleRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task<RoleEntity?> GetByIdAsync(int id)
        {
            return await _context.Roles.FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Roles.AnyAsync(r => r.Id == id);
        }
    }
}

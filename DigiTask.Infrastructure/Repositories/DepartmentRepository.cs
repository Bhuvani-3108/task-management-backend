using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly ApplicationDbContext _context;

        public DepartmentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<DepartmentEntity>> GetAllAsync(bool? isActive = null)
        {
            var query = _context.Departments.AsNoTracking().AsQueryable();

            if (isActive.HasValue)
            {
                query = query.Where(d => d.IsActive == isActive.Value);
            }

            return await query
                .OrderBy(d => d.Id)
                .ToListAsync();
        }

        public async Task<DepartmentEntity?> GetByIdAsync(int id)
        {
            return await _context.Departments
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<DepartmentEntity?> GetByNameAsync(string name)
        {
            var normalized = name.Trim().ToLower();
            return await _context.Departments
                .FirstOrDefaultAsync(d => d.DepartmentName.ToLower() == normalized);
        }

        public async Task<bool> ExistsAsync(string name, int? excludeId = null)
        {
            var normalized = name.Trim().ToLower();
            var query = _context.Departments
                .Where(d => d.DepartmentName.ToLower() == normalized);

            if (excludeId.HasValue)
            {
                query = query.Where(d => d.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<DepartmentEntity> CreateAsync(DepartmentEntity department)
        {
            department.CreatedAt = DateTime.UtcNow;
            _context.Departments.Add(department);
            await _context.SaveChangesAsync();
            return department;
        }

        public async Task UpdateAsync(DepartmentEntity department)
        {
            department.UpdatedAt = DateTime.UtcNow;
            _context.Departments.Update(department);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(DepartmentEntity department)
        {
            _context.Departments.Remove(department);
            await _context.SaveChangesAsync();
        }

        public async Task<int> GetTotalCountAsync()
        {
            return await _context.Departments.CountAsync();
        }
    }
}


using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly ApplicationDbContext _context;

        public EmployeeRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<EmployeeEntity> CreateAsync(EmployeeEntity employee)
        {
            await _context.Employees.AddAsync(employee);

            await _context.SaveChangesAsync();

            return employee;
        }

        public async Task<EmployeeEntity?> GetByEmailAsync(string email)
        {
            return await _context.Employees
                .FirstOrDefaultAsync(x => x.Email == email);
        }

        public async Task<EmployeeEntity?> GetByIdAsync(int id)
        {
            return await _context.Employees
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<List<EmployeeEntity>> GetByIdsAsync(IEnumerable<int> ids)
        {
            var employeeIds = ids.Distinct().ToArray();
            if (employeeIds.Length == 0)
            {
                return new List<EmployeeEntity>();
            }

            return await _context.Employees
                .Where(employee => employeeIds.Contains(employee.Id))
                .ToListAsync();
        }

        public async Task UpdateAsync(EmployeeEntity employee)
        {
            _context.Employees.Update(employee);

            await _context.SaveChangesAsync();
        }
        public async Task DeleteAsync(EmployeeEntity employee)
        {
            _context.Employees.Remove(employee);

            await _context.SaveChangesAsync();
        }
        public async Task<int> GetRoleCountAsync(RoleType role)
        {
            return await _context.Employees
                .CountAsync(x => x.Role == role);
        }

        public async Task<(IEnumerable<EmployeeEntity> Items, int TotalCount)> GetAllAsync(
           string? search,
           int? department,
           bool? isActive,
           int page,
           int pageSize)
        {
            var query = _context.Employees.AsNoTracking().AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department.Value);
            }
            if (isActive.HasValue)
            {
                query = query.Where(x => x.IsActive == isActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.FirstName.Contains(search) ||
                    x.LastName.Contains(search) ||
                    x.Email.Contains(search) ||
                    (x.FirstName + " " + x.LastName).Contains(search));
            }

            var totalCount = await query.CountAsync();

            var items = await query
               .OrderByDescending(x => x.CreatedAt)
               .Skip((page - 1) * pageSize)
               .Take(pageSize)
               .ToListAsync();

            return (items, totalCount);
        }

        public async Task<int> GetTotalEmployeesCountAsync()
        {
            return await _context.Employees
                .CountAsync(x => x.IsActive);
        }

        public async Task<List<EmployeeEntity>> GetByDepartmentAsync(
            int department)
        {
            return await _context.Employees
                .AsNoTracking()
                .Where(x => x.Department == department && x.IsActive)
                .OrderBy(x => x.FirstName)
                .ToListAsync();
        }

    }
}
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface IAdminRepository
    {
        Task<AdminEntity?> GetByEmailAsync(string email);
        Task<AdminEntity?> GetByIdAsync(int id);
        Task<List<AdminEntity>> GetByRoleAsync(RoleType role);
        Task CreateAsync(AdminEntity admin);
        Task UpdateAsync(AdminEntity admin);
        Task DeleteAsync(AdminEntity admin);
    }
}

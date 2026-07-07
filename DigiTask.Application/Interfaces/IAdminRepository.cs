using DigiTask.Core.Entities;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface IAdminRepository
    {
        Task<AdminEntity?> GetByEmailAsync(string email);
        Task<AdminEntity?> GetByIdAsync(int id);
        Task UpdateAsync(AdminEntity admin);
    }
}

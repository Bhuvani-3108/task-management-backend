using DigiTask.Core.Entities;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface IRoleRepository
    {
        Task<RoleEntity?> GetByIdAsync(int id);
        Task<bool> ExistsAsync(int id);
    }
}

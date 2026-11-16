using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshTokenEntity token);
        Task<RefreshTokenEntity?> GetByTokenAsync(string token);
        Task RevokeAllForUserAsync(int userId, RoleType role);
        Task SaveChangesAsync();
    }
}

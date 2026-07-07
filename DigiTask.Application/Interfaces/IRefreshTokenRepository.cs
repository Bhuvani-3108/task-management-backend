using DigiTask.Core.Entities;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshTokenEntity token);
        Task<RefreshTokenEntity?> GetByTokenAsync(string token);
        Task SaveChangesAsync();
    }
}

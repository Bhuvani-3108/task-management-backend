using DigiTask.Core.Entities;

namespace DigiTask.Application.Interfaces
{
    public interface IPasswordResetTokenRepository
    {
        Task AddAsync(PasswordResetTokenEntity token);
        Task<PasswordResetTokenEntity?> GetValidTokenAsync(string email, string token, DateTime now);
        Task<PasswordResetTokenEntity?> GetValidTokenOnlyAsync(string token, DateTime now);
        Task InvalidateExistingTokensAsync(string email);
        Task SaveChangesAsync();
    }
}

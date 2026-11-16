using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class PasswordResetTokenRepository : IPasswordResetTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public PasswordResetTokenRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(PasswordResetTokenEntity token)
        {
            await _context.PasswordResetTokens.AddAsync(token);
        }

        public async Task<PasswordResetTokenEntity?> GetValidTokenAsync(string email, string token, DateTime now)
        {
            return await _context.PasswordResetTokens
                .Where(x => x.Email == email && x.Token == token && !x.IsUsed && x.ExpiresAt >= now)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task<PasswordResetTokenEntity?> GetValidTokenOnlyAsync(string token, DateTime now)
        {
            return await _context.PasswordResetTokens
                .Where(x => x.Token == token && !x.IsUsed && x.ExpiresAt >= now)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task InvalidateExistingTokensAsync(string email)
        {
            var existing = await _context.PasswordResetTokens
                .Where(x => x.Email == email && !x.IsUsed)
                .ToListAsync();

            foreach (var item in existing)
            {
                item.IsUsed = true;
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}

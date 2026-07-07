using DigiTask.Core.Entities;
using Microsoft.EntityFrameworkCore;
using DigiTask.Application.Interfaces;
using DigiTask.Infrastructure.Data;
using System;
using System.Threading.Tasks;

namespace DigiTask.Infrastructure.Repositories
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly ApplicationDbContext _context;
        public RefreshTokenRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(RefreshTokenEntity token)
        {
            await _context.RefreshTokens.AddAsync(token);
        }

        public async Task<RefreshTokenEntity?> GetByTokenAsync(string token)
        {
            return await _context.RefreshTokens

                .FirstOrDefaultAsync(x => x.Token == token);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}

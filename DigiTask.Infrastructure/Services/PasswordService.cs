using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace DigiTask.Infrastructure.Services
{
    public class PasswordService : IPasswordService
    {
        private readonly PasswordHasher<AdminEntity> _hasher = new();

        public string Hash(string plainPassword)
        {
            var dummy = new AdminEntity();

            return _hasher.HashPassword(dummy, plainPassword);
        }

        public bool Verify(string hashedPassword, string plainPassword)
        {
            var dummy = new AdminEntity();

            var result = _hasher.VerifyHashedPassword(
                dummy,
                hashedPassword,
                plainPassword);

            return result == PasswordVerificationResult.Success;
        }
    }
}
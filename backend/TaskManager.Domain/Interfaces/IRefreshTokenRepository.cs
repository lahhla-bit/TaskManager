using System;
using System.Threading.Tasks;
using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken> GetByTokenHashAsync(string tokenHash);
        Task<RefreshToken> CreateAsync(RefreshToken refreshToken);
        Task<bool> TryRevokeAsync(Guid id);
        Task RevokeAllForUserAsync(Guid userId);
    }
}

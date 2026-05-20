using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Application.Services
{
    public class UserCacheService : IUserCacheService
    {
        private readonly IUserRepository _userRepository;
        private readonly IDistributedCache _cache;

        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);

        public UserCacheService(IUserRepository userRepository, IDistributedCache cache)
        {
            _userRepository = userRepository;
            _cache = cache;
        }

        public async Task<string> GetUsernameByIdAsync(Guid userId)
        {
            var key = $"user:username:{userId}";

            var cached = await _cache.GetStringAsync(key);
            if (cached != null)
                return cached;

            var user = await _userRepository.GetByIdAsync(userId);
            if (user?.Username == null)
                return null;

            await _cache.SetStringAsync(key, user.Username, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheTtl
            });

            return user.Username;
        }
    }
}

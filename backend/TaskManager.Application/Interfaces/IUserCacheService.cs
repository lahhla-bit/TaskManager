using System;
using System.Threading.Tasks;

namespace TaskManager.Application.Interfaces
{
    public interface IUserCacheService
    {
        /// <summary>
        /// Retorna o username pelo userId, buscando no Redis (TTL 30 min) antes de ir ao banco.
        /// </summary>
        Task<string> GetUsernameByIdAsync(Guid userId);
    }
}

using System;

namespace TaskManager.Domain.Entities
{
    public class RefreshToken
    {
        public Guid Id { get; private set; }
        public string TokenHash { get; private set; } = string.Empty;
        public Guid UserId { get; private set; }
        public DateTime ExpiresAt { get; private set; }
        public DateTime LastUsedAt { get; private set; }
        public bool IsRevoked { get; private set; }
        public DateTime CreatedAt { get; private set; }

        public User User { get; private set; } = null!;

        protected RefreshToken() { }

        public RefreshToken(string tokenHash, Guid userId, DateTime expiresAt)
        {
            Id = Guid.NewGuid();
            TokenHash = tokenHash;
            UserId = userId;
            ExpiresAt = expiresAt;
            LastUsedAt = DateTime.UtcNow;
            IsRevoked = false;
            CreatedAt = DateTime.UtcNow;
        }

        public void Revoke() => IsRevoked = true;

        public void UpdateLastUsed() => LastUsedAt = DateTime.UtcNow;

        public bool IsExpiredByInactivity(int inactivityMinutes) =>
            DateTime.UtcNow > LastUsedAt.AddMinutes(inactivityMinutes);

        public bool IsAbsolutelyExpired() => DateTime.UtcNow > ExpiresAt;

        public bool IsActive(int inactivityMinutes) =>
            !IsRevoked && !IsAbsolutelyExpired() && !IsExpiredByInactivity(inactivityMinutes);
    }
}

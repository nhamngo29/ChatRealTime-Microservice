using AuthService.Domain.ValueObjects;

namespace AuthService.Application.Interfaces;

public interface IRefreshTokenStore
{
    Task StoreAsync(RefreshTokenData tokenData, CancellationToken cancellationToken = default);
    Task<RefreshTokenData?> GetAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default);
    Task<RefreshTokenData?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default);
    Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

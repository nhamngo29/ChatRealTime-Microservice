using System.Text.Json;
using AuthService.Application.Interfaces;
using AuthService.Domain.ValueObjects;
using StackExchange.Redis;

namespace AuthService.Infrastructure.TokenStore;

public sealed class RedisRefreshTokenStore : IRefreshTokenStore
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private const string KeyPrefix = "refresh_token:";
    private const string TokenIndexPrefix = "token_index:";

    public RedisRefreshTokenStore(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    public async Task StoreAsync(RefreshTokenData tokenData, CancellationToken cancellationToken = default)
    {
        var key = GetKey(tokenData.UserId, tokenData.DeviceId);
        var tokenIndexKey = GetTokenIndexKey(tokenData.Token);
        var expiry = tokenData.ExpiresAt - DateTime.UtcNow;

        if (expiry <= TimeSpan.Zero)
        {
            return;
        }

        var json = JsonSerializer.Serialize(tokenData);

        // Store the token data with user+device key
        await _db.StringSetAsync(key, json, expiry);

        // Create an index by token value for quick lookup
        var indexValue = $"{tokenData.UserId}:{tokenData.DeviceId}";
        await _db.StringSetAsync(tokenIndexKey, indexValue, expiry);
    }

    public async Task<RefreshTokenData?> GetAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId, deviceId);
        var json = await _db.StringGetAsync(key);

        if (json.IsNullOrEmpty)
        {
            return null;
        }

        return JsonSerializer.Deserialize<RefreshTokenData>(json.ToString());
    }

    public async Task<RefreshTokenData?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var tokenIndexKey = GetTokenIndexKey(token);
        var indexValue = await _db.StringGetAsync(tokenIndexKey);

        if (indexValue.IsNullOrEmpty)
        {
            return null;
        }

        var parts = indexValue.ToString().Split(':');
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var userId))
        {
            return null;
        }

        var deviceId = parts[1];
        var tokenData = await GetAsync(userId, deviceId, cancellationToken);

        // Verify the token matches (security check)
        if (tokenData is not null && tokenData.Token == token)
        {
            return tokenData;
        }

        return null;
    }

    public async Task RemoveAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId, deviceId);
        
        // First get the token to remove its index
        var json = await _db.StringGetAsync(key);
        if (!json.IsNullOrEmpty)
        {
            var tokenData = JsonSerializer.Deserialize<RefreshTokenData>(json.ToString());
            if (tokenData is not null)
            {
                var tokenIndexKey = GetTokenIndexKey(tokenData.Token);
                await _db.KeyDeleteAsync(tokenIndexKey);
            }
        }

        await _db.KeyDeleteAsync(key);
    }

    public async Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var server = _redis.GetServer(_redis.GetEndPoints().First());
        var pattern = $"{KeyPrefix}{userId}:*";

        await foreach (var key in server.KeysAsync(pattern: pattern))
        {
            // Get token data to remove index
            var json = await _db.StringGetAsync(key);
            if (!json.IsNullOrEmpty)
            {
                var tokenData = JsonSerializer.Deserialize<RefreshTokenData>(json.ToString());
                if (tokenData is not null)
                {
                    var tokenIndexKey = GetTokenIndexKey(tokenData.Token);
                    await _db.KeyDeleteAsync(tokenIndexKey);
                }
            }
            await _db.KeyDeleteAsync(key);
        }
    }

    private static string GetKey(Guid userId, string deviceId) => $"{KeyPrefix}{userId}:{deviceId}";
    private static string GetTokenIndexKey(string token) => $"{TokenIndexPrefix}{token}";
}

using System.Collections.Concurrent;

namespace Mehia.Api.Security;

public sealed record RefreshTokenEntry(int UserId, DateTimeOffset ExpiresAt);

public interface IRefreshTokenStore
{
    void Store(string tokenHash, RefreshTokenEntry entry);
    bool TryConsume(string tokenHash, out RefreshTokenEntry entry);
    void Revoke(string tokenHash);
}

/// <summary>
/// Almacena únicamente hashes SHA-256 de refresh tokens de un solo uso (rotación).
/// </summary>
internal sealed class InMemoryRefreshTokenStore : IRefreshTokenStore
{
    private readonly ConcurrentDictionary<string, RefreshTokenEntry> _tokens = new(StringComparer.Ordinal);

    public void Store(string tokenHash, RefreshTokenEntry entry)
    {
        _tokens[tokenHash] = entry;
        if (_tokens.Count > 1000)
            Prune();
    }

    public bool TryConsume(string tokenHash, out RefreshTokenEntry entry) =>
        _tokens.TryRemove(tokenHash, out entry!);

    public void Revoke(string tokenHash) => _tokens.TryRemove(tokenHash, out _);

    private void Prune()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var (hash, entry) in _tokens)
        {
            if (entry.ExpiresAt <= now)
                _tokens.TryRemove(hash, out _);
        }
    }
}

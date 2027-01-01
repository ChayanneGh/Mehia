using System.Collections.Concurrent;

namespace Mehia.Api.Security;

public interface ILoginLockoutStore
{
    bool IsLocked(string key, DateTimeOffset now);
    void RecordFailedAttempt(string key, LoginSecuritySettings settings, DateTimeOffset now);
    void Reset(string key);
}

/// <summary>
/// Bloqueo temporal por correo tras N intentos fallidos. En memoria: se reinicia con el proceso,
/// sin requerir cambios de esquema en la base de datos.
/// </summary>
internal sealed class InMemoryLoginLockoutStore : ILoginLockoutStore
{
    private readonly ConcurrentDictionary<string, LockoutEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public bool IsLocked(string key, DateTimeOffset now) =>
        _entries.TryGetValue(key, out var entry) && entry.LockedUntil > now;

    public void RecordFailedAttempt(string key, LoginSecuritySettings settings, DateTimeOffset now)
    {
        _entries.AddOrUpdate(
            key,
            _ => CreateEntry(1, settings, now),
            (_, existing) => existing.LockedUntil > now ? existing : CreateEntry(existing.Failures + 1, settings, now));

        if (_entries.Count > 1000)
            Prune(now);
    }

    public void Reset(string key) => _entries.TryRemove(key, out _);

    private static LockoutEntry CreateEntry(int failures, LoginSecuritySettings settings, DateTimeOffset now)
    {
        if (failures >= settings.MaxFailedAttempts)
            return new LockoutEntry(0, now + settings.LockoutDuration, now);

        return new LockoutEntry(failures, DateTimeOffset.MinValue, now);
    }

    private void Prune(DateTimeOffset now)
    {
        foreach (var (key, entry) in _entries)
        {
            if (entry.LockedUntil <= now && now - entry.LastFailureAt > TimeSpan.FromHours(1))
                _entries.TryRemove(key, out _);
        }
    }

    private sealed record LockoutEntry(int Failures, DateTimeOffset LockedUntil, DateTimeOffset LastFailureAt);
}

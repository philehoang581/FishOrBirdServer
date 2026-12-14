using System.Collections.Concurrent;
using FishOrBirdServer.Models;

namespace FishOrBirdServer.Services;

public class UserStore
{
    private readonly ConcurrentDictionary<string, UserRecord> _users = new();

    public UserRecord LoginOrCreate(string username)
    {
        var key = username.Trim().ToLowerInvariant();
        var user = _users.GetOrAdd(key, _ => new UserRecord
        {
            Username = username.Trim(),
            PlayCount = 0
        });

        lock (user)
        {
            user.SocketToken = Guid.NewGuid().ToString("N");
        }

        return user;
    }

    public int IncrementPlayCount(string username)
    {
        var key = username.Trim().ToLowerInvariant();
        if (_users.TryGetValue(key, out var user))
        {
            lock (user)
            {
                user.PlayCount++;
                return user.PlayCount;
            }
        }

        return 0;
    }

    public bool ValidateToken(string username, string token)
    {
        var key = username.Trim().ToLowerInvariant();
        if (!_users.TryGetValue(key, out var user) || string.IsNullOrWhiteSpace(token))
            return false;

        lock (user)
        {
            return user.SocketToken == token;
        }
    }
}
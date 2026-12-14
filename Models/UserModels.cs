namespace FishOrBirdServer.Models;

public class UserRecord
{
    public string Username { get; set; } = string.Empty;
    public int PlayCount { get; set; }
    public string SocketToken { get; set; } = string.Empty;
}

public record LoginRequest(string Username);

public record LoginResponse(
    string Username,
    int PlayCount,
    string SocketToken,
    string SocketHost,
    int SocketPort
);

public record IncrementPlayResponse(string Username, int PlayCount);

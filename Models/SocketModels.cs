using System.Net.Sockets;

namespace FishOrBirdServer.Models;

public class SocketPacket
{
    // Các loại gói tin: "auth", "pos", "room_joined", "state"
    public string Type { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public float X { get; set; }
    public float Y { get; set; }
    public Dictionary<string, PlayerPosDto>? Players { get; set; }
}

public record PlayerPosDto(string Username, float X, float Y);

public class ClientSession
{
    public required string SessionId { get; init; }
    public required TcpClient Client { get; init; }
    public required StreamWriter Writer { get; init; }
    public string Username { get; set; } = string.Empty;
    public bool IsAuthenticated { get; set; }
    public string? RoomId { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
}

public class GameRoom
{
    public required string RoomId { get; init; }
    public List<ClientSession> Members { get; } = [];
    public object SyncRoot { get; } = new();
}

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using FishOrBirdServer.Models;

namespace FishOrBirdServer.Services;

public class GameSocketServer(UserStore userStore, ILogger<GameSocketServer> logger) : BackgroundService
{
    private const int Port = 7777;
    private readonly ConcurrentDictionary<string, GameRoom> _rooms = new();
    private readonly object _matchLock = new();
    private GameRoom? _waitingRoom;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();
        logger.LogInformation("FishOrBird TCP Socket Server đang chạy tại port {Port}", Port);

        _ = BroadcastLoopAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var tcpClient = await listener.AcceptTcpClientAsync(stoppingToken);
            _ = HandleClientAsync(tcpClient, stoppingToken);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        var sessionId = Guid.NewGuid().ToString("N");
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        var session = new ClientSession
        {
            SessionId = sessionId,
            Client = client,
            Writer = writer
        };

        try
        {
            while (!ct.IsCancellationRequested && client.Connected)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line is null) break;

                var packet = JsonSerializer.Deserialize<SocketPacket>(line);
                if (packet is null) continue;

                if (packet.Type == "auth")
                {
                    if (userStore.ValidateToken(packet.Username, packet.Token))
                    {
                        session.Username = packet.Username;
                        session.IsAuthenticated = true;
                        JoinWaitingRoom(session);
                    }
                }
                else if (packet.Type == "pos" && session.IsAuthenticated)
                {
                    session.X = packet.X;
                    session.Y = packet.Y;
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Client {User} ngắt kết nối hoặc lỗi socket", session.Username);
        }
        finally
        {
            RemoveFromRoom(session);
            client.Close();
        }
    }

    private void JoinWaitingRoom(ClientSession session)
    {
        GameRoom joinedRoom;
        lock (_matchLock)
        {
            if (_waitingRoom is null)
            {
                _waitingRoom = new GameRoom
                {
                    RoomId = $"room_{Guid.NewGuid().ToString("N")[..6]}"
                };
                _waitingRoom.Members.Add(session);
                session.RoomId = _waitingRoom.RoomId;
                _rooms[_waitingRoom.RoomId] = _waitingRoom;
                joinedRoom = _waitingRoom;
            }
            else
            {
                _waitingRoom.Members.Add(session);
                session.RoomId = _waitingRoom.RoomId;
                joinedRoom = _waitingRoom;
                _waitingRoom = null;
            }
        }

        var notify = JsonSerializer.Serialize(new SocketPacket
        {
            Type = "room_joined",
            RoomId = joinedRoom.RoomId,
            Username = session.Username
        });

        List<ClientSession> targets;
        lock (joinedRoom.SyncRoot)
        {
            targets = [.. joinedRoom.Members];
        }

        foreach (var member in targets)
        {
            _ = SafeSendAsync(member, notify);
        }
    }

    private void RemoveFromRoom(ClientSession session)
    {
        if (session.RoomId is null) return;
        if (_rooms.TryGetValue(session.RoomId, out var room))
        {
            lock (room.SyncRoot)
            {
                room.Members.RemoveAll(m => m.SessionId == session.SessionId);
                if (room.Members.Count == 0)
                {
                    _rooms.TryRemove(room.RoomId, out _);
                }
            }
        }
    }

    private async Task BroadcastLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        while (await timer.WaitForNextTickAsync(ct))
        {
            foreach (var room in _rooms.Values)
            {
                List<ClientSession> snapshotMembers;
                lock (room.SyncRoot)
                {
                    if (room.Members.Count < 2) continue;
                    snapshotMembers = [.. room.Members];
                }

                var dict = snapshotMembers.ToDictionary(
                    m => m.Username,
                    m => new PlayerPosDto(m.Username, m.X, m.Y)
                );

                var payload = JsonSerializer.Serialize(new SocketPacket
                {
                    Type = "state",
                    RoomId = room.RoomId,
                    Players = dict
                });

                foreach (var member in snapshotMembers)
                {
                    _ = SafeSendAsync(member, payload);
                }
            }
        }
    }

    private static async Task SafeSendAsync(ClientSession session, string jsonLine)
    {
        try
        {
            await session.Writer.WriteLineAsync(jsonLine);
        }
        catch
        {
            // Kết nối đã đóng, vòng lặp đọc sẽ tự dọn dẹp
        }
    }
}

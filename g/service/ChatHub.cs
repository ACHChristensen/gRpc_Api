using System.Collections.Concurrent;
using Grpc.Core;
using ChatGrpc;
using g.Services;

public class ChatHub
{
    private readonly ConcurrentDictionary<
        string,
        ConcurrentDictionary<IServerStreamWriter<ChatMessage>, byte>
    > _rooms = new();

    // =========================
    // JOIN ROOM STREAM
    // =========================
    public void Join(string roomId, IServerStreamWriter<ChatMessage> stream)
    {
        ChatValidation.EnsureRoomValid(roomId);

        if (stream == null)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Stream cannot be null"));
        }

        var room = _rooms.GetOrAdd(
            roomId,
            _ => new ConcurrentDictionary<IServerStreamWriter<ChatMessage>, byte>());

        room.TryAdd(stream, 0);
    }

    // =========================
    // LEAVE ROOM STREAM
    // =========================
    public void Leave(string roomId, IServerStreamWriter<ChatMessage> stream)
    {
        ChatValidation.EnsureRoomValid(roomId);

        if (stream == null)
            return;

        if (_rooms.TryGetValue(roomId, out var room))
        {
            room.TryRemove(stream, out _);

            // cleanup empty room
            if (room.IsEmpty)
            {
                _rooms.TryRemove(roomId, out _);
            }
        }
    }

    // =========================
    // BROADCAST MESSAGE
    // =========================
    public async Task Broadcast(string roomId, ChatMessage message)
    {
        ChatValidation.EnsureRoomValid(roomId);

        if (message == null)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Message cannot be null"));
        }

        if (!_rooms.TryGetValue(roomId, out var room))
            return;

        var deadConnections = new List<IServerStreamWriter<ChatMessage>>();

        foreach (var client in room.Keys)
        {
            try
            {
                await client.WriteAsync(message);
            }
            catch
            {
                deadConnections.Add(client);
            }
        }

        // cleanup dead connections safely
        foreach (var dead in deadConnections)
        {
            room.TryRemove(dead, out _);
        }

        // cleanup empty room
        if (room.IsEmpty)
        {
            _rooms.TryRemove(roomId, out _);
        }
    }
}
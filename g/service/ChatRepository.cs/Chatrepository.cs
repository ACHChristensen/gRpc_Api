using Microsoft.EntityFrameworkCore;
using ChatGrpc;
using g.models;
using g.context;
using Google.Protobuf.WellKnownTypes;

public class ChatRepository : IChatRepository
{
    private readonly IDbContextFactory<PostContext> _factory;

    public ChatRepository(IDbContextFactory<PostContext> factory)
    {
        _factory = factory;
    }

    public async Task<string> CreateRoomAsync()
    {
        using var db = _factory.CreateDbContext();

        var room = new ChatRooms
        {
            Id = Guid.NewGuid().ToString()
        };

        db.ChatRooms.Add(room);
        await db.SaveChangesAsync();

        return room.Id;
    }

    public async Task<bool> RoomExistsAsync(string roomId)
    {
        using var db = _factory.CreateDbContext();
        return await db.ChatRooms.AnyAsync(r => r.Id == roomId);
    }

    public async Task<ChatMessages> SaveMessageAsync(
        string roomId, string senderId, string content)
    {
        using var db = _factory.CreateDbContext();

        var msg = new ChatMessages
        {
            Id = Guid.NewGuid().ToString(),
            RoomId = roomId,
            SenderId = senderId,
            Content = content,
            SentAt = DateTime.UtcNow
        };

        db.ChatMessages.Add(msg);
        await db.SaveChangesAsync();

        return msg;
    }

    public async Task<List<ChatRoom>> GetRoomsAsync()
    {
        using var db = _factory.CreateDbContext();

        return await db.ChatRooms
            .Select(r => new ChatRoom { Id = r.Id })
            .ToListAsync();
    }

    public async IAsyncEnumerable<ChatMessage> StreamMessagesAsync(
        string roomId,
        int pageSize,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        using var db = _factory.CreateDbContext();

        var messages = await db.ChatMessages
            .Where(m => m.RoomId == roomId)
            .OrderBy(m => m.SentAt)
            .Take(pageSize)
            .ToListAsync(ct);

        foreach (var msg in messages)
        {
            yield return new ChatMessage
            {
                Id = msg.Content,
                RoomId = msg.RoomId,
                SenderId = msg.SenderId,
                Content = msg.Content,
                SentAt = Timestamp.FromDateTime(
                    DateTime.SpecifyKind(msg.SentAt, DateTimeKind.Utc))
            };
        }
    }

    public async Task<bool> IsUserInRoomAsync(string roomId, string userId)
    {
        using var db = _factory.CreateDbContext();
      return await db.UsersHasChatRooms
        .AnyAsync(x =>
            x.ChatRooms_Id == roomId &&
            x.Users_idUsers == userId);
    }

    public async Task AddUserToRoomAsync(string roomId, string userId)
    {
        bool alreadyJoined = await IsUserInRoomAsync(roomId, userId);
        if (alreadyJoined)
        return;

        using var db = _factory.CreateDbContext();
        db.UsersHasChatRooms.Add(new g.models.UsersHasChatRooms
        {
            ChatRooms_Id = roomId,
            Users_idUsers = userId
        });

        await db.SaveChangesAsync();
    }

    public async Task RemoveUserFromRoomAsync(string roomId, string userId)
    {
        using var db = _factory.CreateDbContext();
        var entry = await db.UsersHasChatRooms
            .FirstOrDefaultAsync(x =>
                x.ChatRooms_Id == roomId &&
                x.Users_idUsers == userId);

        if (entry != null)
        {
            db.UsersHasChatRooms.Remove(entry);
            await db.SaveChangesAsync();
        }
    }

/// <summary>
/// Checks if a user is a member of the room and throws a PERMISSION_DENIED gRPC error if not.
/// </summary>
/// <param name="userId"> The ID of the user to check. </param>
/// <returns> true if the user exists, false otherwise. </returns>
    public async Task<bool> UserExistsAsync(string userId)
    {
        using var db = _factory.CreateDbContext();
        return await db.Users.AnyAsync(u => u.IdUsers == userId);
    }
}
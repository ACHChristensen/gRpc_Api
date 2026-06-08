using g.models;
using ChatGrpc;

public interface IChatRepository
{
    Task<string> CreateRoomAsync();
    Task<bool> RoomExistsAsync(string roomId);
    Task<ChatMessages> SaveMessageAsync(string roomId, string senderId, string content);
    Task<List<ChatRoom>> GetRoomsAsync();
    IAsyncEnumerable<ChatMessage> StreamMessagesAsync(string roomId, int pageSize, CancellationToken ct);

    Task<bool> IsUserInRoomAsync(string roomId, string userId);
    Task AddUserToRoomAsync(string roomId, string userId);

    Task RemoveUserFromRoomAsync(string roomId, string userId);

    Task<bool> UserExistsAsync(string userId);
}
using ChatGrpc;
using Grpc.Core;
using Google.Protobuf.WellKnownTypes;
using g.models;

namespace g.Services
{
    public class ChatServiceImp : ChatService.ChatServiceBase
    {
        private readonly IChatRepository _repo;
        private readonly ChatHub _hub;
        private readonly RateLimiter _rateLimiter;

        public ChatServiceImp(
            IChatRepository repo,
            ChatHub hub,
            RateLimiter rateLimiter)
        {
            _repo = repo;
            _hub = hub;
            _rateLimiter = rateLimiter;
        }

        // =========================
        // CREATE ROOM
        // =========================
        public override async Task<CreateRoomResponse> CreateRoom(
            CreateRoomRequest request,
            ServerCallContext context)
        {
            ChatValidation.EnsureNotRateLimited(
                _rateLimiter.CanCreateRoom("system"),
                "CreateRoom");

            var roomId = await _repo.CreateRoomAsync();

            return new CreateRoomResponse
            {
                RoomId = roomId
            };
        }

        // =========================
        // JOIN ROOM
        // =========================
public override async Task<JoinRoomResponse> JoinRoom(
    JoinRoomRequest request,
    ServerCallContext context)
{
    ChatValidation.EnsureJoinRequestValid(
        request.RoomId,
        request.UserId);

    ChatValidation.EnsureNotRateLimited(
        _rateLimiter.CanJoinRoom(request.UserId),
        "JoinRoom");

    var userExists = await _repo.UserExistsAsync(request.UserId);
    ChatValidation.EnsureUserExists(userExists);

    var roomExists = await _repo.RoomExistsAsync(request.RoomId);
    ChatValidation.EnsureRoomExists(roomExists);

    var alreadyMember = await _repo.IsUserInRoomAsync(
        request.RoomId,
        request.UserId);

    ChatValidation.EnsureUserNotAlreadyInRoom(alreadyMember);

    await _repo.AddUserToRoomAsync(request.RoomId, request.UserId);

    return new JoinRoomResponse { Success = true };
}

        // =========================
        // SEND MESSAGE
        // =========================
public override async Task<SendMessageResponse> SendMessage(
    SendMessageRequest request,
    ServerCallContext context)
{
    ChatValidation.EnsureRoomValid(request.RoomId);
    ChatValidation.EnsureUserValid(request.SenderId);
    ChatValidation.EnsureMessageValid(request.Content);

    ChatValidation.EnsureNotRateLimited(
        _rateLimiter.CanSendMessage(request.SenderId),
        "SendMessage");

    var userExists = await _repo.UserExistsAsync(request.SenderId);
    ChatValidation.EnsureUserExists(userExists);

    var roomExists = await _repo.RoomExistsAsync(request.RoomId);
    ChatValidation.EnsureRoomExists(roomExists);

    var isMember = await _repo.IsUserInRoomAsync(
        request.RoomId,
        request.SenderId);

    ChatValidation.EnsureUserIsMember(isMember);

    var msg = await _repo.SaveMessageAsync(
        request.RoomId,
        request.SenderId,
        request.Content);

    await _hub.Broadcast(request.RoomId, new ChatMessage
    {
        RoomId = msg.RoomId,
        SenderId = msg.SenderId,
        Content = msg.Content,
        SentAt = Timestamp.FromDateTime(
            DateTime.SpecifyKind(msg.SentAt, DateTimeKind.Utc))
    });

    return new SendMessageResponse
    {
        Success = true,
        Message = "Sent"
    };
}
        // =========================
        // GET ROOMS
        // =========================
public override async Task<GetRoomsResponse> GetRooms(
    GetRoomsRequest request,
    ServerCallContext context)
{
    ChatValidation.EnsureUserValid(request.UserId);

    var userExists = await _repo.UserExistsAsync(request.UserId);
    ChatValidation.EnsureUserExists(userExists);

    var rooms = await _repo.GetRoomsAsync();

    var response = new GetRoomsResponse();
    response.Rooms.AddRange(rooms);

    return response;
}

        // =========================
        // GET MESSAGES (STREAM)
        // =========================
public override async Task GetMessages(
    GetMessagesRequest request,
    IServerStreamWriter<ChatMessage> responseStream,
    ServerCallContext context)
{
    ChatValidation.EnsureRoomValid(request.RoomId);

    var roomExists = await _repo.RoomExistsAsync(request.RoomId);
    ChatValidation.EnsureRoomExists(roomExists);

    ChatValidation.EnsureNotRateLimited(
        _rateLimiter.CanSendMessage(request.RoomId),
        "GetMessages");

    await foreach (var msg in _repo.StreamMessagesAsync(
        request.RoomId,
        request.PageSize > 0 ? request.PageSize : 50,
        context.CancellationToken))
    {
        await responseStream.WriteAsync(msg);
    }
}

        // =========================
        // BIDIRECTIONAL CHAT
        // =========================
public override async Task Chat(
    IAsyncStreamReader<SendMessageRequest> requestStream,
    IServerStreamWriter<ChatMessage> responseStream,
    ServerCallContext context)
{
    await foreach (var request in requestStream.ReadAllAsync(context.CancellationToken))
    {
        ChatValidation.EnsureRoomValid(request.RoomId);
        ChatValidation.EnsureUserValid(request.SenderId);
        ChatValidation.EnsureMessageValid(request.Content);

        var userExists = await _repo.UserExistsAsync(request.SenderId);
        ChatValidation.EnsureUserExists(userExists);

        var roomExists = await _repo.RoomExistsAsync(request.RoomId);
        ChatValidation.EnsureRoomExists(roomExists);

        if (!_rateLimiter.CanSendMessage(request.SenderId))
            continue;

        var isMember = await _repo.IsUserInRoomAsync(
            request.RoomId,
            request.SenderId);

        ChatValidation.EnsureUserIsMember(isMember);

        var msg = await _repo.SaveMessageAsync(
            request.RoomId,
            request.SenderId,
            request.Content);

        await _hub.Broadcast(request.RoomId, new ChatMessage
        {
            RoomId = msg.RoomId,
            SenderId = msg.SenderId,
            Content = msg.Content,
            SentAt = Timestamp.FromDateTime(
                DateTime.SpecifyKind(msg.SentAt, DateTimeKind.Utc))
        });
    }
}

        // =========================
        // LEAVE ROOM
        // =========================
public override async Task<LeaveRoomResponse> LeaveRoom(
    LeaveRoomRequest request,
    ServerCallContext context)
{
    ChatValidation.EnsureUserValid(request.UserId);
    ChatValidation.EnsureRoomValid(request.RoomId);

    var userExists = await _repo.UserExistsAsync(request.UserId);
    ChatValidation.EnsureUserExists(userExists);

    var roomExists = await _repo.RoomExistsAsync(request.RoomId);
    ChatValidation.EnsureRoomExists(roomExists);

    ChatValidation.EnsureNotRateLimited(
        _rateLimiter.CanJoinRoom(request.UserId),
        "LeaveRoom");

    await _repo.RemoveUserFromRoomAsync(
        request.RoomId,
        request.UserId);

    return new LeaveRoomResponse
    {
        Success = true
    };
}
    }
}
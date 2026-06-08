using Grpc.Core;

namespace g.Services
{


    public static class ChatValidation
    {

        /// <summary>
        /// Checks if a room exists and throws a NOT_FOUND gRPC error if it doesn't.
        /// </summary>
        /// <param name="exists"></param>
        /// <exception cref="RpcException"></exception>
        public static void EnsureRoomExists(bool exists)
        {
            if (!exists)
                throw new RpcException(new Status(
                    StatusCode.NotFound,
                    "Room does not exist"));
        }

/// <summary>
/// Checks if a user is a member of the room and throws a PERMISSION_DENIED gRPC error if not.
/// </summary>
/// <param name="isMember"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureUserIsMember(bool isMember)
        {
            if (!isMember)
                throw new RpcException(new Status(
                    StatusCode.PermissionDenied,
                    "User is not a member"));
        }

/// <summary>
/// Checks if a userId is valid (not null/empty) and throws an INVALID_ARGUMENT gRPC error if not.
/// </summary>
/// <param name="userId"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureUserValid(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    "UserId required"));
        }

/// <summary>
/// Checks if a user exists and throws a NOT_FOUND gRPC error if not.
/// </summary>
/// <param name="exists"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureUserExists(bool exists)
        {
            if (!exists)
            {
                throw new RpcException(new Status(
                    StatusCode.NotFound,
                    "User does not exist"));
            }
        }

/// <summary>
/// Checks if a message content is valid (not null/empty) and throws an INVALID_ARGUMENT gRPC error if not.
/// </summary>
/// <param name="content"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureMessageValid(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    "Message cannot be empty"));
        }

/// <summary>
/// Checks if a roomId is valid (not null/empty) and throws an INVALID_ARGUMENT gRPC error if not.
/// </summary>
/// <param name="roomId"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureRoomValid(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    "RoomId cannot be empty"));
        }

/// <summary>
/// Checks if an action is allowed by the rate limiter and throws a RESOURCE_EXHAUSTED gRPC error if not.
/// </summary>
/// <param name="allowed"></param>
/// <param name="action"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureNotRateLimited(bool allowed, string action)
        {
            if (!allowed)
            {
                throw new RpcException(new Status(
                    StatusCode.ResourceExhausted,
                    $"Rate limit exceeded: {action}"));
            }
        }


/// <summary>
/// Checks if a user is already in the room and throws an ALREADY_EXISTS gRPC error if so.
/// </summary>
/// <param name="alreadyMember"></param>
/// <exception cref="RpcException"></exception>
        public static void EnsureUserNotAlreadyInRoom(bool alreadyMember)
        {
            if (alreadyMember)
            {
                throw new RpcException(new Status(
                    StatusCode.AlreadyExists,
                    "User is already in the room"));
            }
        }


/// <summary>
/// Validates the JoinRoom request by checking if the roomId and userId are valid (not null/empty).
/// </summary>
/// <param name="roomId"></param>
/// <param name="userId"></param>
        public static void EnsureJoinRequestValid(string roomId, string userId)
        {
            EnsureRoomValid(roomId);
            EnsureUserValid(userId);
        }
    }
}
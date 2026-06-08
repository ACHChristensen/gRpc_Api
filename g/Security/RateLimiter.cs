using System.Collections.Concurrent;

namespace g.Services
{
    public class RateLimiter : IDisposable
    {
        private readonly ConcurrentDictionary<string, UserRateLimit> _userLimits = new();

        private readonly int _messagesPerSecond;
        private readonly int _messagesPerMinute;
        private readonly int _joinsPerMinute;
        private readonly int _roomsPerMinute;
        private readonly int _maxStreamsPerUser;

        private readonly Timer _cleanupTimer;

        public RateLimiter(
            int messagesPerSecond = 5,
            int messagesPerMinute = 100,
            int joinsPerMinute = 20,
            int roomsPerMinute = 5,
            int maxStreamsPerUser = 3)
        {
            _messagesPerSecond = messagesPerSecond;
            _messagesPerMinute = messagesPerMinute;
            _joinsPerMinute = joinsPerMinute;
            _roomsPerMinute = roomsPerMinute;
            _maxStreamsPerUser = maxStreamsPerUser;

            _cleanupTimer = new Timer(
                CleanupExpiredEntries,
                null,
                TimeSpan.FromMinutes(1),
                TimeSpan.FromMinutes(1));
        }

        // =========================
        // CHAT MESSAGE LIMITS
        // =========================

        public bool CanSendMessage(string userId)
        {
            var limit = _userLimits.GetOrAdd(userId, _ => new UserRateLimit());

            lock (limit.SyncRoot)
            {
                limit.Cleanup();

                if (limit.MessageTimestamps.Count >= _messagesPerMinute)
                    return false;

                var now = DateTime.UtcNow;

                var recentMessages =
                    limit.MessageTimestamps.Count(t =>
                        (now - t).TotalSeconds <= 1);

                if (recentMessages >= _messagesPerSecond)
                    return false;

                limit.MessageTimestamps.Enqueue(now);
                limit.LastActivity = now;

                return true;
            }
        }

        // =========================
        // ROOM JOIN LIMITS
        // =========================

        public bool CanJoinRoom(string userId)
        {
            var limit = _userLimits.GetOrAdd(userId, _ => new UserRateLimit());

            lock (limit.SyncRoot)
            {
                limit.Cleanup();

                if (limit.RoomJoinTimestamps.Count >= _joinsPerMinute)
                    return false;

                limit.RoomJoinTimestamps.Enqueue(DateTime.UtcNow);
                limit.LastActivity = DateTime.UtcNow;

                return true;
            }
        }

        // =========================
        // CREATE ROOM LIMITS
        // =========================

        public bool CanCreateRoom(string userId)
        {
            var limit = _userLimits.GetOrAdd(userId, _ => new UserRateLimit());

            lock (limit.SyncRoot)
            {
                limit.Cleanup();

                if (limit.RoomCreateTimestamps.Count >= _roomsPerMinute)
                    return false;

                limit.RoomCreateTimestamps.Enqueue(DateTime.UtcNow);
                limit.LastActivity = DateTime.UtcNow;

                return true;
            }
        }

        // =========================
        // STREAM LIMITS
        // =========================

        public bool CanOpenStream(string userId)
        {
            var limit = _userLimits.GetOrAdd(userId, _ => new UserRateLimit());

            return limit.ActiveStreams < _maxStreamsPerUser;
        }

        public void RecordStreamOpened(string userId)
        {
            var limit = _userLimits.GetOrAdd(userId, _ => new UserRateLimit());

            Interlocked.Increment(ref limit.ActiveStreams);
            limit.LastActivity = DateTime.UtcNow;
        }

        public void RecordStreamClosed(string userId)
        {
            if (_userLimits.TryGetValue(userId, out var limit))
            {
                Interlocked.Decrement(ref limit.ActiveStreams);

                if (limit.ActiveStreams < 0)
                    limit.ActiveStreams = 0;
            }
        }

        // =========================
        // HELPER METHODS
        // =========================

        public int GetRemainingMessagesPerSecond(string userId)
        {
            if (!_userLimits.TryGetValue(userId, out var limit))
                return _messagesPerSecond;

            lock (limit.SyncRoot)
            {
                var oneSecondAgo = DateTime.UtcNow.AddSeconds(-1);

                var sent =
                    limit.MessageTimestamps.Count(t => t >= oneSecondAgo);

                return Math.Max(0, _messagesPerSecond - sent);
            }
        }

        // =========================
        // CLEANUP
        // =========================

        private void CleanupExpiredEntries(object? state)
        {
            var now = DateTime.UtcNow;

            var expiredKeys = _userLimits
                .Where(x =>
                    (now - x.Value.LastActivity).TotalMinutes > 5 &&
                    x.Value.ActiveStreams == 0)
                .Select(x => x.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                _userLimits.TryRemove(key, out _);
            }
        }

        public void Dispose()
        {
            _cleanupTimer.Dispose();
        }
    }

    public class UserRateLimit
    {
        public object SyncRoot { get; } = new();

        public Queue<DateTime> MessageTimestamps { get; } = new();

        public Queue<DateTime> RoomJoinTimestamps { get; } = new();

        public Queue<DateTime> RoomCreateTimestamps { get; } = new();

        public int ActiveStreams;

        public DateTime LastActivity { get; set; } = DateTime.UtcNow;

        public void Cleanup()
        {
            var oneMinuteAgo = DateTime.UtcNow.AddMinutes(-1);

            while (
                MessageTimestamps.Count > 0 &&
                MessageTimestamps.Peek() < oneMinuteAgo)
            {
                MessageTimestamps.Dequeue();
            }

            while (
                RoomJoinTimestamps.Count > 0 &&
                RoomJoinTimestamps.Peek() < oneMinuteAgo)
            {
                RoomJoinTimestamps.Dequeue();
            }

            while (
                RoomCreateTimestamps.Count > 0 &&
                RoomCreateTimestamps.Peek() < oneMinuteAgo)
            {
                RoomCreateTimestamps.Dequeue();
            }

            LastActivity = DateTime.UtcNow;
        }
    }
}
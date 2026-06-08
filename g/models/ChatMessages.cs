namespace g.models
{
    public class ChatMessages
    {
        public string Id { get; set; }
        public string RoomId { get; set; }
        public string Content { get; set; }
        public string SenderId { get; set; }

        public DateTime SentAt { get; set; }
    }
}
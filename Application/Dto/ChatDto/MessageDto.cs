using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dto.ChatDto
{
    public class MessageDto
    {
        public Guid Id { get; set; }
        public Guid ConversationId { get; set; }
        public long SenderId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public Guid? ReplyToMessageId { get; set; }

        public DateTime? EditedAt { get; set; }
        public MessageDto? ReplyTo { get; set; }

        // بازارسال
        public long? ForwardedFromUserId { get; set; }
        public string? ForwardedFromName { get; set; }
    }
}

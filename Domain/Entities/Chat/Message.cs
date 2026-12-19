using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Chat
{
    public class Message
    {
        public Guid Id { get; set; }
        public Guid ConversationId { get; set; }
        public long SenderId { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid? ReplyToMessageId { get; set; }
        public Message? ReplyToMessage { get; set; }
        public DateTime? EditedAt { get; set; }

        // بازارسال: فرستندهٔ اصلی و نام او (null یعنی نام پنهان شده یا فوروارد نیست)
        public long? ForwardedFromUserId { get; set; }
        public string? ForwardedFromName { get; set; }


        public bool IsDeletedForEveryone { get; set; }
        public ICollection<MessageDeletion> Deletions { get; set; } = new List<MessageDeletion>();
    }
}


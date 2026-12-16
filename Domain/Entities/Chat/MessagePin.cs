using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Chat
{
    public class MessagePin
    {
        public Guid Id { get; set; }
        public Guid ConversationId { get; set; }
        public Guid MessageId { get; set; }
        public Message Message { get; set; }
        public long PinnedByUserId { get; set; }
        public bool IsShared { get; set; }   // true = برای همه، false = فقط برای PinnedByUserId
        public DateTime PinnedAt { get; set; }
    }
}

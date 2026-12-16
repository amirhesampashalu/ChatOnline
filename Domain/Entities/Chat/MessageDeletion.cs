using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Chat
{
    public class MessageDeletion
    {
        public Guid MessageId { get; set; }
        public Message Message { get; set; }
        public long UserId { get; set; }
        public DateTime DeletedAt { get; set; }
    }
}

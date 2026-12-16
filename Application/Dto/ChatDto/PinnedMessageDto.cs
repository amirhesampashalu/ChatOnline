using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dto.ChatDto
{
   public class PinnedMessageDto
    {

        public Guid Id { get; set; }            // Id خود پیام
        public string Content { get; set; }
        public bool IsShared { get; set; }
        public DateTime PinnedAt { get; set; }
    }

    public class PinResultDto
    {
        public Guid ConversationId { get; set; }
        public Guid MessageId { get; set; }
        public bool Pinned { get; set; }        // true = پین شد، false = برداشته شد
        public bool Shared { get; set; }        // برای همه یا فقط برای خودش
        public bool Changed { get; set; }
        public PinnedMessageDto? Message { get; set; }
    }
}

using Application.Dto.ChatDto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.SendMessage
{
    public class SendMessageCommand:IRequest<MessageDto>
    {
        public long SenderId { get; set; }          // از Hub پر می‌شود، نه از کلاینت
        public Guid ConversationId { get; set; }
        public string Content { get; set; } = string.Empty;
        public Guid? ReplyToMessageId { get; set; }

    }
}

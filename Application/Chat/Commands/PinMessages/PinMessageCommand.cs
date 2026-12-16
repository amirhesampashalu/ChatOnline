using Application.Dto.ChatDto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.PinMessages
{
    public class PinMessageCommand:IRequest<PinResultDto>
    {
        public Guid ConversationId { get; set; }
        public Guid MessageId { get; set; }
        public long UserId { get; set; }
        public bool Pin { get; set; }
        public bool ForEveryone { get; set; }
    }
}

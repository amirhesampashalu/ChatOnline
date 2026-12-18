using Application.Dto.ChatDto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.EditMessages
{
    public class EditMessageCommand : IRequest<MessageDto?>
    {
        public Guid MessageId { get; set; }
        public string UserId { get; set; } = "";
        public string Content { get; set; } = "";
    }
}

using Application.Dto.ChatDto;
using Domain.Entities.Chat;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.GetMessages
{
    public class GetMessageQuery : IRequest<List<MessageDto>>
    {
        public long UserId { get; set; }
        public Guid ConversationId { get; set; }
        public int PageSize { get; set; } = 30;
        public DateTime? Before { get; set; }
    }
}

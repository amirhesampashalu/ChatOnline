using Application.Dto.ChatDto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.GetUserConversations
{
    public class GetUserConversationsQuery:IRequest<List<ConversationDto>>
    {
        public long UserId { get; set; }

    }
}

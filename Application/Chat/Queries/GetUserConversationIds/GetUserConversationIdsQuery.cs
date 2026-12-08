using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.GetUserConversationIds
{
    public class GetUserConversationIdsQuery : IRequest<List<Guid>>
    {
        public long UserId { get; set; }
    }
}

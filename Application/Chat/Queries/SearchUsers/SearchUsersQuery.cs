using Application.Dto.ChatDto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.SearchUsers
{
  public class SearchUsersQuery:IRequest<List<UserSearchDto>>
    {
        public long CurrentUserId { get; set; }
        public string Term { get; set; } = string.Empty;
    }
}

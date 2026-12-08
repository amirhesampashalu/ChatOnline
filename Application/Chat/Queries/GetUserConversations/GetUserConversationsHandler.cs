using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.GetUserConversations
{
    public class GetUserConversationsHandler : IRequestHandler<GetUserConversationsQuery, List<ConversationDto>>
    {

        private readonly IDataBaseContext _context;
        public GetUserConversationsHandler(IDataBaseContext context)
        {
            _context = context;
        }
        public async Task<List<ConversationDto>> Handle(GetUserConversationsQuery request, CancellationToken cancellationToken)
        {
            return await _context.Conversations.AsNoTracking().Where(c => c.Participants.Any(p => p.UserId == request.UserId))
                 .Select(c => new ConversationDto
                 {
                     Id = c.Id,
                     Title = c.Title ?? string.Empty,
                     Type = c.Type,
                     participantRole = c.Participants.Where(p => p.UserId == request.UserId)
                     .Select(p => p.Role)
                     .FirstOrDefault(),
                     MemberCount=c.Participants.Count(),
                     CreatedAt=c.CreatedAt,

                 }).OrderByDescending(c => c.CreatedAt)
                 .ToListAsync(cancellationToken);
        }
    }
}

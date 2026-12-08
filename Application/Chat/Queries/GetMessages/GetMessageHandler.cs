using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Chat.Queries.GetMessages
{
    public class GetMessageHandler : IRequestHandler<GetMessageQuery, List<MessageDto>>
    {
        private readonly IDataBaseContext _context;
        private readonly UserManager<User> _userManager;

        public GetMessageHandler(IDataBaseContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<List<MessageDto>> Handle(GetMessageQuery request, CancellationToken cancellationToken)
        {
            var isMember = await _context.conversationParticipants.AnyAsync(p =>
                p.ConversationId == request.ConversationId &&
                p.UserId == request.UserId,
                cancellationToken);

            if (!isMember)
                throw new UnauthorizedAccessException("User is not a member of the conversation");

            var pageSize = request.PageSize <= 0 ? 30 : Math.Min(request.PageSize, 100);

            var query = _context.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == request.ConversationId);

            if (request.Before.HasValue)
                query = query.Where(m => m.CreatedAt < request.Before.Value);

            var messages = await query
                .OrderByDescending(m => m.CreatedAt)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var senderIds = messages.Select(m => m.SenderId).Distinct().ToList();

            var names = await _userManager.Users
                .AsNoTracking()
                .Where(u => senderIds.Contains(u.Id))
                .ToDictionaryAsync(
                    u => u.Id,
                    u => u.UserName,   // یا u.FirstName + " " + u.LastName
                    cancellationToken);

            var result = messages
                .Select(m => new MessageDto
                {
                    Id = m.Id,
                    ConversationId = m.ConversationId,
                    SenderId = m.SenderId,
                    SenderName = names.TryGetValue(m.SenderId, out var name) ? name : string.Empty,
                    Content = m.Content,
                    CreatedAt = m.CreatedAt
                })
                .Reverse()
                .ToList();

            return result;
        }
    }
}
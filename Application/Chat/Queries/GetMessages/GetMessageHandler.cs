﻿﻿﻿﻿﻿﻿﻿﻿﻿using Application.Dto.ChatDto;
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
           .Where(m => m.ConversationId == request.ConversationId
           && !m.IsDeletedForEveryone
           && !m.Deletions.Any(d => d.UserId == request.UserId));




            if (request.Before.HasValue)
                query = query.Where(m => m.CreatedAt < request.Before.Value);

            var messages = await query
                .AsNoTracking()
                .OrderByDescending(m => m.CreatedAt)
                 .Take(pageSize)
                  .ToListAsync(cancellationToken);
            // پیام‌های مرجعِ ریپلای (برای نمایش نقل‌قول در تاریخچه)
            var replyIds = messages
                .Where(m => m.ReplyToMessageId.HasValue)
                .Select(m => m.ReplyToMessageId!.Value)
                .Distinct()
                .ToList();

            var originals = replyIds.Count == 0
                ? new List<MessageDto>()
                : await _context.Messages
                  .AsNoTracking()
                  .Where(m => replyIds.Contains(m.Id))
                       .Select(m => new MessageDto
                       {
                       Id = m.Id,
                        SenderId = m.SenderId,
                        Content = (m.IsDeletedForEveryone
                         || m.Deletions.Any(d => d.UserId == request.UserId))
                          ? "این پیام حذف شده است"
                        : m.Content
                       })
                         .ToListAsync(cancellationToken);

            var replyMap = originals.ToDictionary(o => o.Id);

            var senderIds = messages.Select(m => m.SenderId)
                .Concat(originals.Select(o => o.SenderId))
                .Distinct()
                .ToList();

            var names = await _userManager.Users
                .AsNoTracking()
                .Where(u => senderIds.Contains(u.Id))
                .ToDictionaryAsync(
                    u => u.Id,
                    u => u.UserName,   // یا u.FirstName + " " + u.LastName
                    cancellationToken);

            var result = messages
                .Select(m =>
                {
                    MessageDto? reply = null;
                    if (m.ReplyToMessageId is Guid rid && replyMap.TryGetValue(rid, out var original))
                    {
                        reply = new MessageDto
                        {
                            Id = original.Id,
                            Content = original.Content,
                            SenderId = original.SenderId,
                            SenderName = names.TryGetValue(original.SenderId, out var rn) ? (rn ?? string.Empty) : string.Empty
                        };
                    }

                    return new MessageDto
                    {
                        Id = m.Id,
                        ConversationId = m.ConversationId,
                        SenderId = m.SenderId,
                        SenderName = names.TryGetValue(m.SenderId, out var name) ? (name ?? string.Empty) : string.Empty,
                        Content = m.Content,
                        CreatedAt = m.CreatedAt,
                        ReplyToMessageId = m.ReplyToMessageId,
                        EditedAt = m.EditedAt,
                        ForwardedFromUserId = m.ForwardedFromUserId,
                        ForwardedFromName = m.ForwardedFromName,
                        ReplyTo = reply
                    };
                })
                .Reverse()
                .ToList();

            return result;
        }
    }
}
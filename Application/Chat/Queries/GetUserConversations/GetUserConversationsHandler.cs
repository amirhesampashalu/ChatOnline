﻿﻿﻿﻿﻿using Application.Dto;
using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Chat.Queries.GetUserConversations
{
    public class GetUserConversationsHandler : IRequestHandler<GetUserConversationsQuery, List<ConversationDto>>
    {
        private readonly IDataBaseContext _context;
        private readonly UserManager<User> _userManager;

        public GetUserConversationsHandler(IDataBaseContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<List<ConversationDto>> Handle(GetUserConversationsQuery request, CancellationToken cancellationToken)
        {
            // چت‌ها از دیتابیس اصلی
            var conversations = await _context.Conversations
                .AsNoTracking()
                .Where(c => c.Participants.Any(p => p.UserId == request.UserId))
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new ConversationDto
                {
                    Id = c.Id,
                    Title = c.Title ?? string.Empty,
                    Type = c.Type,
                    participantRole = c.Participants.Where(p => p.UserId == request.UserId).Select(p => p.Role).FirstOrDefault(),
                    MemberCount = c.Participants.Count(),
                    CreatedAt = c.CreatedAt,
                    OtherUserId = c.Participants.Where(p => p.UserId != request.UserId).Select(p => p.UserId).FirstOrDefault(),
                    LastMessageAt = c.Messages
                    .Where(m => !m.IsDeletedForEveryone
                     && !m.Deletions.Any(d => d.UserId == request.UserId))
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => (DateTime?)m.CreatedAt)
                    .FirstOrDefault(),
                    LastMessageSenderId = c.Messages
                    .Where(m => !m.IsDeletedForEveryone
                     && !m.Deletions.Any(d => d.UserId == request.UserId))
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => (long?)m.SenderId)
                    .FirstOrDefault(),
                    LastMessageContent = c.Messages
                    .Where(m => !m.IsDeletedForEveryone
                     && !m.Deletions.Any(d => d.UserId == request.UserId))
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => m.Content)
                    .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            // اسم‌ها از Identity
            var ids = conversations.Select(c => c.OtherUserId).ToList();

            var names = await _userManager.Users
                .Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FirstName + " " + u.LastName, cancellationToken);

            // برای چت خصوصی، اسم طرف مقابل
            foreach (var c in conversations)
            {
                if (c.Type == ConversationType.Direct && names.TryGetValue(c.OtherUserId, out var name))
                    c.Title = name;
            }

            // پین‌ها: عمومی‌ها + پین‌های شخصی همین کاربر
            var convIds = conversations.Select(c => c.Id).ToList();

            var pinRows = await _context.MessagePins
                        .AsNoTracking()
               .Where(p => convIds.Contains(p.ConversationId)
                 && (p.IsShared || p.PinnedByUserId == request.UserId)
                 && !p.Message.IsDeletedForEveryone                                        
                 && !p.Message.Deletions.Any(d => d.UserId == request.UserId))            
                 .OrderBy(p => p.PinnedAt)
               .Select(p => new
                {
                 p.ConversationId,
                 p.MessageId,
                 p.IsShared,
                 p.PinnedAt,
                 p.Message.Content
                 })
                 .ToListAsync(cancellationToken);
            //حالا که همه‌ی پین‌ها در حافظه هستند، آن‌ها را بر اساس ConversationId دسته‌بندی می‌کند. هر دسته یعنی پین‌های یک گفتگو.
            var pinsByConv = pinRows
                .GroupBy(p => p.ConversationId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(p => new PinnedMessageDto
                    {
                        Id = p.MessageId,
                        Content = p.Content.Length > 100 ? p.Content.Substring(0, 100) + "…" : p.Content,
                        IsShared = p.IsShared,
                        PinnedAt = p.PinnedAt
                    }).ToList());

            foreach (var c in conversations)
            {
                if (pinsByConv.TryGetValue(c.Id, out var list))
                    c.PinnedMessages = list;
            }

            return conversations;
        }
    }
}
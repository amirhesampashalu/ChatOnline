﻿using Application.Interfaces.Context;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Chat.Commands.DeleteMessages
{
    public class DeleteMessagesHandler : IRequestHandler<DeleteMessagesCommand, DeleteMessagesResult>
    {
        private readonly IDataBaseContext _context;

        public DeleteMessagesHandler(IDataBaseContext context)
        {
            _context = context;
        }

        public async Task<DeleteMessagesResult> Handle(
            DeleteMessagesCommand request, CancellationToken cancellationToken)
        {
            var userId = request.UserId;

            var isMember = await _context.conversationParticipants.AnyAsync(
                x => x.ConversationId == request.ConversationId && x.UserId == userId,
                cancellationToken);
            if (!isMember)
                throw new UnauthorizedAccessException("شما عضو این گفتگو نیستید.");

            var messages = await _context.Messages
                .Where(m => request.MessageIds.Contains(m.Id)
                         && m.ConversationId == request.ConversationId
                         && !m.IsDeletedForEveryone)
                .ToListAsync(cancellationToken);

            var alreadyDeleted = await _context.MessageDeletions
                .Where(d => d.UserId == userId && request.MessageIds.Contains(d.MessageId))
                .Select(d => d.MessageId)
                .ToListAsync(cancellationToken);

            var deleted = new List<Guid>();
            var skipped = new List<Guid>();

            foreach (var msg in messages)
            {
                if (request.DeleteForEveryone)
                {
                    // حذف دوطرفه: برای همه اعضای گفتگو حذف میشود
                    msg.IsDeletedForEveryone = true;
                    deleted.Add(msg.Id);
                }
                else if (alreadyDeleted.Contains(msg.Id))
                {
                    // قبلا برای همین کاربر حذف شده
                    skipped.Add(msg.Id);
                }
                else
                {
                    // حذف فقط برای خودم
                    _context.MessageDeletions.Add(new MessageDeletion
                    {
                        MessageId = msg.Id,
                        UserId = userId,
                        DeletedAt = DateTime.UtcNow
                    });
                    deleted.Add(msg.Id);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return new DeleteMessagesResult(deleted, skipped);
        }
    }
}
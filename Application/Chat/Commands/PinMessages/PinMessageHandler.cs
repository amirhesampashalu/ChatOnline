using Application.Dto;
using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.PinMessages
{
    public class PinMessageHandler : IRequestHandler<PinMessageCommand, PinResultDto>
    {
        private readonly IDataBaseContext _context;
        public PinMessageHandler(IDataBaseContext Context)
        {
            _context = Context;
        }
        public async Task<PinResultDto> Handle(PinMessageCommand request, CancellationToken cancellationToken)
        {

            var participant = await _context.conversationParticipants
         .AsNoTracking()
         .Include(p => p.Conversation)
         .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId && p.UserId == request.UserId, cancellationToken);
            if (participant == null)
                throw new HubException("شما عضو این گفتگو نیستید.");
              var canShare = ConversationPermissions.CanPin(participant.Conversation.Type, participant.Role);

            // پیام باید داخل همین گفتگو باشد
            var msg = await _context.Messages.AsNoTracking()
                .Where(m => m.Id == request.MessageId && m.ConversationId == request.ConversationId)
                .Select(m => new { m.Id, m.Content })
                .FirstOrDefaultAsync(cancellationToken);
            if (msg == null)
                throw new HubException("پیام پیدا نشد.");

            var pins = await _context.MessagePins
         .Where(x => x.MessageId == request.MessageId && (x.IsShared || x.PinnedByUserId == request.UserId))
         .ToListAsync(cancellationToken);
            var shared = pins.FirstOrDefault(x => x.IsShared);
            var mine = pins.FirstOrDefault(x => !x.IsShared);

            var changed = false;
            var resultShared = false;
            var now = DateTime.UtcNow;
            if (request.Pin)
            {
                if (request.ForEveryone)
                {
                    if (!canShare)
                        throw new HubException("فقط مالک و ادمین‌ها می‌توانند برای همه پین کنند.");

                    // پین‌های شخصی این پیام دیگر اضافه‌اند
                    await _context.MessagePins
                        .Where(x => x.MessageId == request.MessageId && !x.IsShared)
                        .ExecuteDeleteAsync(cancellationToken);

                    if (shared == null)
                    {
                        _context.MessagePins.Add(new MessagePin
                        {
                            Id = Guid.NewGuid(),
                            ConversationId = request.ConversationId,
                            MessageId = request.MessageId,
                            PinnedByUserId = request.UserId,
                            IsShared = true,
                            PinnedAt = now
                        });
                        changed = true;
                    }
                    resultShared = true;
                }
                else
                {
                    // اگر قبلاً برای همه پین شده، همان کافی است
                    if (shared == null && mine == null)
                    {
                        _context.MessagePins.Add(new MessagePin
                        {
                            Id = Guid.NewGuid(),
                            ConversationId = request.ConversationId,
                            MessageId = request.MessageId,
                            PinnedByUserId = request.UserId,
                            IsShared = false,
                            PinnedAt = now
                        });
                        changed = true;
                    }
                    resultShared = false;
                }
            }
            else
            {
                if (shared != null)
                {
                    if (!canShare)
                        throw new HubException("فقط مالک و ادمین‌ها می‌توانند پین عمومی را بردارند.");
                    _context.MessagePins.Remove(shared);
                    changed = true; resultShared = true;
                }
                else if (mine != null)
                {
                    _context.MessagePins.Remove(mine);
                    changed = true; resultShared = false;
                }
            }

            if (changed) await _context.SaveChangesAsync(cancellationToken);

            return new PinResultDto
            {
                ConversationId =request .ConversationId,
                MessageId =request .MessageId,
                Pinned = request.Pin,
                Shared = resultShared,
                Changed = changed,
                Message = request.Pin
                    ? new PinnedMessageDto
                    {
                        Id = msg.Id,
                        Content = msg.Content.Length > 100 ? msg.Content.Substring(0, 100) + "…" : msg.Content,
                        IsShared = resultShared,
                        PinnedAt = now
                    }
                    : null
            };
        }
    }
}

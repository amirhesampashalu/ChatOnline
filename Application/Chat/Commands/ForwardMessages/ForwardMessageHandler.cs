using Application.Chat.Commands.GetOrCreateDirectConversation;
using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Chat.Commands.ForwardMessages
{
    /// <summary>
    /// بازارسال پیام(ها) به مقصدهای مشخص.
    /// - فرستندهٔ بازارسال = کاربر جاری (UserId)
    /// - مقصدها: گفتگوهای موجود (TargetConversationIds) + کاربران (TargetUserIds → گفتگوی خصوصی)
    /// - نام/شناسهٔ فرستندهٔ اصلی در ForwardedFrom* ذخیره می‌شود (یا مثل تلگرام پنهان می‌ماند)
    /// - نقل‌قول ریپلای در بازارسال منتقل نمی‌شود
    /// </summary>
    public class ForwardMessageHandler : IRequestHandler<ForwardMessageCommand, List<MessageDto>>
    {
        private readonly IDataBaseContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IMediator _mediator;

        public ForwardMessageHandler(IDataBaseContext context, UserManager<User> userManager, IMediator mediator)
        {
            _context = context;
            _userManager = userManager;
            _mediator = mediator;
        }

        public async Task<List<MessageDto>> Handle(ForwardMessageCommand request, CancellationToken cancellationToken)
        {
            if (request.SourceMessageIds == null || request.SourceMessageIds.Length == 0)
                throw new InvalidOperationException("هیچ پیامی برای بازارسال انتخاب نشده است.");

            // ۱) ساخت فهرست مقصدها (گفتگوهای موجود + کاربران)
            var targetIds = new List<Guid>();

            var convTargets = request.TargetConversationIds ?? Array.Empty<Guid>();
            if (convTargets.Length > 0)
            {
                var myConvs = await _context.conversationParticipants
                    .AsNoTracking()

                    .Where(p => p.UserId == request.UserId && convTargets.Contains(p.ConversationId))
                    .Select(p => new { p.ConversationId, p.Conversation.Type, p.Role })
                    .ToListAsync(cancellationToken);

                var missing = convTargets.Except(myConvs.Select(x => x.ConversationId)).ToList();
                if (missing.Count > 0)
                    throw new UnauthorizedAccessException("شما عضو برخی گفتگوهای مقصد نیستید.");

                foreach (var c in myConvs)
                {
                    if (!ConversationPermissions.CanSend(c.Type, c.Role))
                        throw new UnauthorizedAccessException("فقط مالک و ادمین‌ها می‌توانند در این گفتگو پیام بفرستند.");
                    targetIds.Add(c.ConversationId);
                }
            }

            var userTargets = request.TargetUserIds ?? Array.Empty<long>();
            foreach (var uid in userTargets)
            {
                if (uid == request.UserId) continue;
                var cid = await _mediator.Send(new GetOrCreateDirectConversionCommand
                {
                    UserId = request.UserId,
                    OtherUserId = uid
                }, cancellationToken);
                targetIds.Add(cid);
            }

            targetIds = targetIds.Distinct().ToList();
            if (targetIds.Count == 0)
                throw new InvalidOperationException("مقصدی انتخاب نشده است.");

            // ۲) پیام‌های مبدأ را بخوان (و مطمئن شو کاربر به گفتگوی آن‌ها دسترسی دارد)
            var sources = await _context.Messages
                .AsNoTracking()
                .Where(m => request.SourceMessageIds.Contains(m.Id) && !m.IsDeletedForEveryone)
                .ToListAsync(cancellationToken);

            if (sources.Count == 0)
                throw new InvalidOperationException("پیام(های) مورد بازارسال پیدا نشدند.");

            var srcConvIds = sources.Select(m => m.ConversationId).Distinct().ToList();
            var allowedConvs = await _context.conversationParticipants
                .AsNoTracking()
                .Where(p => p.UserId == request.UserId && srcConvIds.Contains(p.ConversationId))
                .Select(p => p.ConversationId)
                .ToListAsync(cancellationToken);

            sources = sources.Where(m => allowedConvs.Contains(m.ConversationId)).ToList();
            if (sources.Count == 0)
                throw new UnauthorizedAccessException("به پیام‌های انتخاب‌شده دسترسی ندارید.");

            // ۳) نام فرستندهٔ اصلی هر پیام (برای ذخیره در پیام بازارسال‌شده)
            var sourceSenderIds = sources.Select(m => m.SenderId).Distinct().ToList();
            var senders = await _userManager.Users
                .AsNoTracking()
                .Where(u => sourceSenderIds.Contains(u.Id))
                .ToDictionaryAsync(
                    u => u.Id,
                    u => (u.FirstName + " " + u.LastName).Trim(),
                    cancellationToken);

            var me = await _userManager.FindByIdAsync(request.UserId.ToString());
            var myName = me is null ? string.Empty : (me.FirstName + " " + me.LastName).Trim();

            var now = DateTime.UtcNow;
            var forwarded = new List<Message>();

            foreach (var toConv in targetIds)
            {
                foreach (var m in sources.OrderBy(m => m.CreatedAt))
                {
                    var senderName = senders.TryGetValue(m.SenderId, out var n) ? (n ?? string.Empty) : string.Empty;
                    forwarded.Add(new Message
                    {
                        Id = Guid.NewGuid(),
                        ConversationId = toConv,
                        SenderId = request.UserId,                        // فرستندهٔ واقعی = کاربر جاری
                        Content = m.Content,
                        CreatedAt = now,
                        ReplyToMessageId = null,                          // ریپلای منتقل نمی‌شود
                        ForwardedFromUserId = request.HideSenderName ? null : m.SenderId,
                        ForwardedFromName = request.HideSenderName ? null : (string.IsNullOrWhiteSpace(senderName) ? null : senderName)
                    });
                }
            }

            _context.Messages.AddRange(forwarded);
            await _context.SaveChangesAsync(cancellationToken);

            // ۴) DTOها (ConversationId برای دسته‌بندی در هاب)
            return forwarded.Select(f => new MessageDto
            {
                Id = f.Id,
                ConversationId = f.ConversationId,
                SenderId = f.SenderId,
                SenderName = myName,
                Content = f.Content,
                CreatedAt = f.CreatedAt,
                ForwardedFromUserId = f.ForwardedFromUserId,
                ForwardedFromName = f.ForwardedFromName
            }).ToList();
        }
    }
}

using Application.Chat.Commands.SendMessage;
using Application.Chat;
using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities.Chat;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public class SendMessageHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly IDataBaseContext _context;
    private readonly UserManager<User> _userManager;

    public SendMessageHandler(IDataBaseContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        // خالی بودن و طول متن قبلاً توسط Validator چک شده
        var content = request.Content.Trim();

        var participant = await _context.conversationParticipants
            .AsNoTracking()
            .Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId
                                   && p.UserId == request.SenderId, cancellationToken);

        if (participant == null)
            throw new UnauthorizedAccessException("شما عضو این گفتگو نیستید.");

        if (!ConversationPermissions.CanSend(participant.Conversation.Type, participant.Role))
            throw new UnauthorizedAccessException("فقط مالک و ادمین‌ها می‌توانند پیام بفرستند.");

        MessageDto? replyPreview = null;

        if (request.ReplyToMessageId is Guid replyId)
        {
            var original = await _context.Messages
                .AsNoTracking()
                .Where(m => m.Id == replyId && m.ConversationId == request.ConversationId)
                .Select(m => new { m.Id, m.Content, m.SenderId })
                .FirstOrDefaultAsync(cancellationToken);

            if (original == null)
                throw new InvalidOperationException("پیام مورد ریپلای پیدا نشد.");

            var originalUser = await _userManager.FindByIdAsync(original.SenderId.ToString());

            replyPreview = new MessageDto
            {
                Id = original.Id,
                Content = original.Content,
                SenderId = original.SenderId,
                SenderName = originalUser is null ? string.Empty : $"{originalUser.FirstName} {originalUser.LastName}"
            };
        }
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = request.ConversationId,
            SenderId = request.SenderId,
            Content = content,
            CreatedAt = DateTime.UtcNow,
             ReplyToMessageId = request.ReplyToMessageId
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync(cancellationToken);

        var user = await _userManager.FindByIdAsync(request.SenderId.ToString());
        var senderName = user is null ? string.Empty : $"{user.FirstName} {user.LastName}";

        return new MessageDto
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            SenderName = senderName,
            Content = message.Content,
            CreatedAt = message.CreatedAt,
            ReplyToMessageId = message.ReplyToMessageId,  // جدید
            ReplyTo = replyPreview
        };
    }
}
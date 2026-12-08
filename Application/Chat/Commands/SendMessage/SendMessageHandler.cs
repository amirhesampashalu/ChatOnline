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

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = request.ConversationId,
            SenderId = request.SenderId,
            Content = content,
            CreatedAt = DateTime.UtcNow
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
            CreatedAt = message.CreatedAt
        };
    }
}
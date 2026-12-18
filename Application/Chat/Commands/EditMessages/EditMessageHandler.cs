using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Chat.Commands.EditMessages
{
    public class EditMessageHandler : IRequestHandler<EditMessageCommand, MessageDto?>
    {
        private readonly IDataBaseContext _context;

        public EditMessageHandler(IDataBaseContext context)
        {
            _context = context;
        }

        public async Task<MessageDto?> Handle(EditMessageCommand request, CancellationToken cancellationToken)
        {
            var content = request.Content?.Trim();
            if (string.IsNullOrEmpty(content))
                return null;

            if (!long.TryParse(request.UserId, out var userId))
                return null;

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == request.MessageId, cancellationToken);

            // فقط فرستنده، و فقط اگه پیام برای همه حذف نشده
            if (message == null || message.SenderId != userId || message.IsDeletedForEveryone)
                return null;

            message.Content = content;
            message.EditedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MessageDto
            {
                Id = message.Id,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                Content = message.Content,
                CreatedAt = message.CreatedAt,
                ReplyToMessageId = message.ReplyToMessageId,
                EditedAt = message.EditedAt
            };
        }
    }
}
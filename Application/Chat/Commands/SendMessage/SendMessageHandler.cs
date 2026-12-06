using Application.Chat;
using Application.Chat.Commands.SendMessage;
using Application.Dto.ChatDto;
using Application.Interfaces.Context;
using Domain.Entities;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.CharRoomService.Commands.SendMessage
{
    public class SendMessageHandler : IRequestHandler<SendMessageCommand, MessageDto>
    {
        private const int MaxContentLength = 4000;
        private readonly IDataBaseContext _context;
        private readonly UserManager<User> _userManager;
        public SendMessageHandler(IDataBaseContext  context,UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
            
        }
        public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
        {
            var content=request.Content?.Trim();
            if(string.IsNullOrWhiteSpace(content))
                throw new InvalidOperationException("متن پیام خالی است");
            if (content.Length > MaxContentLength)
                throw new InvalidOperationException("متن پیام بیش از حد طولانی است");
            ///////

            var participant = await _context.conversationParticipants.AsNoTracking().Include(p => p.Conversation)
                .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId &&
                p.UserId == request.SenderId, cancellationToken);

            /////
            if (participant == null)
                throw new UnauthorizedAccessException("شما عضو این گفتگو نیستید.");


            // ۳) قانون ارسال: یک‌به‌یک آزاد؛ گروه و کانال فقط Admin و Owner
            if (!ConversationPermissions.CanSend(participant.Conversation.Type, participant.Role))
                throw new UnauthorizedAccessException("فقط مالک و ادمین‌ها می‌توانند پیام بفرستند.");
            //////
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

            // ۵) نام فرستنده//
            var user = await _userManager.FindByIdAsync(request.SenderId.ToString());
            var senderName = user is null ? string.Empty : $"{user.FirstName} {user.LastName}";

            // ۶) خروجی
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
}

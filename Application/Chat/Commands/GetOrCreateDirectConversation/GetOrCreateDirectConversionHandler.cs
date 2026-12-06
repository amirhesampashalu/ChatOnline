using Application.Interfaces.Context;
using Domain.Entities;
using Domain.Entities.Chat;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.GetOrCreateDirectConversation
{
    public class GetOrCreateDirectConversionHandler : IRequestHandler<GetOrCreateDirectConversionCommand, Guid>
    {
        private readonly IDataBaseContext _context;
        private readonly UserManager<User> _usermanager;
        public GetOrCreateDirectConversionHandler(IDataBaseContext context, UserManager<User> userManager)
        {
            _context = context;
            _usermanager = userManager;
        }
        public async Task<Guid> Handle(GetOrCreateDirectConversionCommand request, CancellationToken cancellationToken)
        {

            if(request.UserId==request.OtherUserId)
            
                throw new InvalidOperationException("نمی‌توانید با خودتان چت بسازید.");

            // ۲) کاربر دوم وجود داشته باشد

            var otherExists = await _usermanager.Users
               .AnyAsync(u => u.Id == request.OtherUserId, cancellationToken);
            if (!otherExists)
                throw new InvalidOperationException("کاربر مورد نظر پیدا نشد.");

            // ۳) کلید یکتا: همیشه کوچک‌تر_بزرگ‌تر
            var min = Math.Min(request.UserId, request.OtherUserId);
            var max = Math.Max(request.UserId, request.OtherUserId);
            var directKey = $"{min}_{max}";


            var existingId = await _context.Conversations.Where(p => p.DirectKey == directKey)
                .Select(p => (Guid?)p.Id).FirstOrDefaultAsync(cancellationToken);


            if (existingId.HasValue)
                return existingId.Value;

            var now=DateTime.UtcNow;
            var conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                CreatedAt = now,
                Type = ConversationType.Direct,
                CreatedByUserId = request.UserId,
                DirectKey = directKey,
            };

            conversation.Participants.Add(new ConversationParticipant
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Role = ParticipantRole.Member,
                JoinedAt = now
            });
            _context.Conversations.Add(conversation);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // دو درخواست همزمان: ایندکس یکتای DirectKey یکی را رد کرده؛ همان گفتگوی ساخته‌شده را بگیر
                var raceId = await _context.Conversations
                    .Where(c => c.DirectKey == directKey)
                    .Select(c => c.Id)
                    .FirstAsync(cancellationToken);
                return raceId;
            }

            return conversation.Id;
        


    }
    }
}

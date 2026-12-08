using Application.Chat.Commands.GetOrCreateDirectConversation;
using Application.Interfaces.Context;
using Domain.Entities.Chat;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public class GetOrCreateDirectConversionHandler
    : IRequestHandler<GetOrCreateDirectConversionCommand, Guid>
{
    private readonly IDataBaseContext _context;
    private readonly UserManager<User> _userManager;

    public GetOrCreateDirectConversionHandler(IDataBaseContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<Guid> Handle(GetOrCreateDirectConversionCommand request, CancellationToken cancellationToken)
    {
        // UserId != OtherUserId قبلاً توسط Validator چک شده

        var otherExists = await _userManager.Users
            .AnyAsync(u => u.Id == request.OtherUserId, cancellationToken);
        if (!otherExists)
            throw new InvalidOperationException("کاربر مورد نظر پیدا نشد.");

        var min = Math.Min(request.UserId, request.OtherUserId);
        var max = Math.Max(request.UserId, request.OtherUserId);
        var directKey = $"{min}_{max}";

        var existingId = await _context.Conversations
            .Where(c => c.DirectKey == directKey)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingId.HasValue)
            return existingId.Value;

        var now = DateTime.UtcNow;
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            Type = ConversationType.Direct,
            CreatedByUserId = request.UserId,
            DirectKey = directKey
        };

        conversation.Participants.Add(new ConversationParticipant
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Role = ParticipantRole.Member,
            JoinedAt = now
        });

        //: طرف مقابل هم باید عضو باشه
        conversation.Participants.Add(new ConversationParticipant
        {
            Id = Guid.NewGuid(),
            UserId = request.OtherUserId,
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
            // دو درخواست همزمان: ایندکس یکتای DirectKey یکی را رد کرده
            return await _context.Conversations
                .Where(c => c.DirectKey == directKey)
                .Select(c => c.Id)
                .FirstAsync(cancellationToken);
        }

        return conversation.Id;
    }
}
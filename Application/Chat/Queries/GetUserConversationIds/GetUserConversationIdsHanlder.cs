using Application.Chat.Queries.GetUserConversationIds;
using Application.Interfaces.Context;
using MediatR;
using Microsoft.EntityFrameworkCore;

public class GetUserConversationIdsHandler : IRequestHandler<GetUserConversationIdsQuery, List<Guid>>
{
    private readonly IDataBaseContext _context;

    public GetUserConversationIdsHandler(IDataBaseContext context)
    {
        _context = context;
    }

    public async Task<List<Guid>> Handle(GetUserConversationIdsQuery request, CancellationToken cancellationToken)
    {
        return await _context.conversationParticipants
            .AsNoTracking()
            .Where(p => p.UserId == request.UserId)
            .Select(p => p.ConversationId)
            .ToListAsync(cancellationToken);
    }
}
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.DeleteMessages
{

    public record DeleteMessagesCommand : IRequest<DeleteMessagesResult>
    {
        public required long UserId { get; init; }
        public required Guid ConversationId { get; init; }
        public required List<Guid> MessageIds { get; init; }
        public required bool DeleteForEveryone { get; init; }
    }
    public record DeleteMessagesResult(List<Guid> DeletedIds, List<Guid> SkippedIds);
}

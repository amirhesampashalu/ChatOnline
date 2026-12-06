using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Chat
{
    public class ConversationParticipant
    {

        public Guid Id { get; set; }
        public Guid ConversationId { get; set; }
        public Conversation Conversation { get; set; } = null!;
        public long UserId { get; set; }
        public DateTime JoinedAt { get; set; }
        public ParticipantRole Role { get; set; }

    }

    public enum ParticipantRole
    {
        Admin=1,
        Member=2,
        Owner=3,
    }
}

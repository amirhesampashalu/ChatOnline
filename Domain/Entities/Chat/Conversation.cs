using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Chat
{
    public class Conversation
    {
        public Guid Id { get; set; }
        public ConversationType Type { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? DirectKey { get; set; }
        public DateTime CreatedAt { get; set; }
        public long CreatedByUserId { get; set; }

        public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
        public ICollection<Message> Messages { get; set; } = new List<Message>();

    }
    public enum ConversationType
    {
        Direct,
        Group,
        Channel,
    }
}

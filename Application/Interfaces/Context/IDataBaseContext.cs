using Domain.Entities.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.Context
{
    public interface IDataBaseContext
    {

        DbSet<ConversationParticipant> conversationParticipants { get; set; }
        DbSet<Message> Messages { get; set; }
        DbSet<Conversation> Conversations { get; set; }
        DbSet<MessagePin> MessagePins { get; set; }
        DbSet<MessageDeletion> MessageDeletions { get; }

        int SaveChanges();
        int SaveChanges(bool acceptAllChangesOnSuccess);
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default);
        EntityEntry Entry(object entity);

    }
}

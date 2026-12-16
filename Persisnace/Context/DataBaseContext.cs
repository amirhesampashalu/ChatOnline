using Application.Interfaces.Context;
using Domain.Entities.Chat;
using Microsoft.EntityFrameworkCore;
using Persisnace.Configurations;
using System.Reflection.Emit;

namespace Persisnace.Context
{
    public class DataBaseContext : DbContext, IDataBaseContext
    {
        public DataBaseContext(DbContextOptions<DataBaseContext> options) : base(options)
        {
        }
        public DbSet<ConversationParticipant>   conversationParticipants { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<MessagePin> MessagePins { get; set; }
        public DbSet<MessageDeletion> MessageDeletions { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Message>()
          .HasOne(m => m.ReplyToMessage)
          .WithMany()
          .HasForeignKey(m => m.ReplyToMessageId)
          .OnDelete(DeleteBehavior.NoAction);
            builder.Entity<MessagePin>(e =>
            {
                e.HasOne(p => p.Message).WithMany().HasForeignKey(p => p.MessageId)
                    .OnDelete(DeleteBehavior.Cascade);   // با حذف پیام، پین هم پاک می‌شود
                e.HasIndex(p => new { p.MessageId, p.PinnedByUserId, p.IsShared }).IsUnique();
                e.HasIndex(p => p.ConversationId);
            });
            builder.ApplyConfiguration(new MessageDeletionConfiguration());

            base.OnModelCreating(builder);
        }
    }
}
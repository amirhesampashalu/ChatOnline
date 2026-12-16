using Domain.Entities.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Persisnace.Configurations
{
    public class MessageDeletionConfiguration : IEntityTypeConfiguration<MessageDeletion>
    {
        public void Configure(EntityTypeBuilder<MessageDeletion> builder)
        {
            builder.HasKey(x => new { x.MessageId, x.UserId });

            builder.HasOne(x => x.Message)
                   .WithMany(m => m.Deletions)
                   .HasForeignKey(x => x.MessageId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => x.UserId);
        }
    }
}

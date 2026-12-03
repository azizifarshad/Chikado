using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class SentReminderConfiguration : IEntityTypeConfiguration<SentReminder>
{
    public void Configure(EntityTypeBuilder<SentReminder> builder)
    {
        builder.ToTable("sent_reminders");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.DedupeKey).HasMaxLength(200).IsRequired();

        builder.HasOne(s => s.RecipientUser)
            .WithMany()
            .HasForeignKey(s => s.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.RecipientUserId, s.DedupeKey }).IsUnique();
    }
}

using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class FeedbackReplyConfiguration : IEntityTypeConfiguration<FeedbackReply>
{
    public void Configure(EntityTypeBuilder<FeedbackReply> builder)
    {
        builder.ToTable("feedback_replies");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Message).HasMaxLength(2000).IsRequired();

        builder.HasOne(r => r.Feedback)
            .WithMany(f => f.Replies)
            .HasForeignKey(r => r.FeedbackId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.AdminUser)
            .WithMany()
            .HasForeignKey(r => r.AdminUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(r => new { r.FeedbackId, r.CreatedAt });
    }
}

using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class UserFollowConfiguration : IEntityTypeConfiguration<UserFollow>
{
    public void Configure(EntityTypeBuilder<UserFollow> builder)
    {
        builder.ToTable("user_follows");
        builder.HasKey(f => new { f.FollowerId, f.FolloweeId });

        builder.Property(f => f.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(FollowStatus.Pending)
            .IsRequired();

        builder.HasOne(f => f.Follower)
            .WithMany(u => u.Following)
            .HasForeignKey(f => f.FollowerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Followee)
            .WithMany(u => u.Followers)
            .HasForeignKey(f => f.FolloweeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(f => new { f.FolloweeId, f.Status });
        builder.HasIndex(f => new { f.FollowerId, f.Status });
    }
}

using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class CalendarEventConfiguration : IEntityTypeConfiguration<CalendarEvent>
{
    public void Configure(EntityTypeBuilder<CalendarEvent> builder)
    {
        builder.ToTable("calendar_events");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Subtitle).HasMaxLength(300);
        builder.Property(e => e.Icon).HasMaxLength(32).IsRequired();
        builder.Property(e => e.Repeat).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(e => e.Source).HasConversion<string>().HasMaxLength(16).IsRequired();

        builder.HasOne(e => e.OwnerUser)
            .WithMany(u => u.CalendarEvents)
            .HasForeignKey(e => e.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.Source, e.OwnerUserId });
    }
}

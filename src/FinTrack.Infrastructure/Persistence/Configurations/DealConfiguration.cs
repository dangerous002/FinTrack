using FinTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinTrack.Infrastructure.Persistence.Configurations;

public class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(d => d.Position)
            .WithMany(p => p.Deals)
            .HasForeignKey(d => d.PositionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Account)
            .WithMany(a => a.Deals)
            .HasForeignKey(d => d.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => d.PositionId);
    }
}
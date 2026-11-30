using FinTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinTrack.Infrastructure.Persistence.Configurations;

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
        builder.Property(p => p.InstrumentType).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(p => p.Portfolio)
            .WithMany(pf => pf.Positions)
            .HasForeignKey(p => p.PortfolioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
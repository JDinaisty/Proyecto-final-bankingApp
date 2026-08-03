using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ConsumptionConfiguration : IEntityTypeConfiguration<Consumption>
    {
        public void Configure(EntityTypeBuilder<Consumption> builder)
        {
            builder.ToTable("Consumptions");

            builder.Property(c => c.Date)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(c => c.Amount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(c => c.CommerceName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(c => c.Status)
                .IsRequired()
                .HasMaxLength(20);
        }
    }
}
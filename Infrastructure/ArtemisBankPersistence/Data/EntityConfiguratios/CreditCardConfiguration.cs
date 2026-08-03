using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CreditCardConfiguration : IEntityTypeConfiguration<CreditCard>
    {
        public void Configure(EntityTypeBuilder<CreditCard> builder)
        {
            builder.ToTable("CreditCards");

            builder.HasIndex(c => c.CardNumber).IsUnique();

            builder.Property(c => c.CardNumber)
                .IsRequired()
                .HasMaxLength(16);

            builder.Property(c => c.CreditLimit)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(c => c.CurrentDebt)
                .IsRequired()
                .HasColumnType("decimal(18, 2)")
                .HasDefaultValue(0m);

            builder.Property(c => c.ExpirationDate)
                .IsRequired()
                .HasMaxLength(5);

            builder.Property(c => c.CVCHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(c => c.Status)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(c => c.ClientId)
                .IsRequired();

            // Relaciones
            builder.HasMany(c => c.Consumptions)
                .WithOne(con => con.CreditCard)
                .HasForeignKey(con => con.CreditCardId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
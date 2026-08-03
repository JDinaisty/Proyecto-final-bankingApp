using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
    {
        public void Configure(EntityTypeBuilder<Transaction> builder)
        {
            builder.ToTable("Transactions");

            builder.Property(t => t.TransactionDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(t => t.Amount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(t => t.TransactionType)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(t => t.Origin)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(t => t.Beneficiary)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(t => t.Status)
                .IsRequired()
                .HasMaxLength(20);

            // El cajero es opcional ya que el cliente también puede hacer transacciones
            builder.Property(t => t.CashierId)
                .IsRequired(false);
        }
    }
}
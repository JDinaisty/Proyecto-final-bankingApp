using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class SavingsAccountConfiguration : IEntityTypeConfiguration<SavingsAccount>
    {
        public void Configure(EntityTypeBuilder<SavingsAccount> builder)
        {
            builder.ToTable("SavingsAccounts");

            builder.HasIndex(sa => sa.AccountNumber).IsUnique();

            builder.Property(sa => sa.AccountNumber)
                .IsRequired()
                .HasMaxLength(9);

            builder.Property(sa => sa.Balance)
                .IsRequired()
                .HasColumnType("decimal(18, 2)")
                .HasDefaultValue(0m);

            builder.Property(sa => sa.Type)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(sa => sa.Status)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(sa => sa.ClientId)
                .IsRequired();

            // Relaciones
            builder.HasMany(sa => sa.Transactions)
                   .WithOne(t => t.SavingsAccount)
                   .HasForeignKey(t => t.SavingsAccountId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
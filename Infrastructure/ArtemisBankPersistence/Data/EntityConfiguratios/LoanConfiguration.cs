using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class LoanConfiguration : IEntityTypeConfiguration<Loan>
    {
        public void Configure(EntityTypeBuilder<Loan> builder)
        {
            builder.ToTable("Loans");

            builder.HasIndex(l => l.LoanNumber).IsUnique();

            builder.Property(l => l.LoanNumber)
                .IsRequired()
                .HasMaxLength(9);

            builder.Property(l => l.CapitalAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(l => l.TermInMonths)
                .IsRequired();

            builder.Property(l => l.AnnualInterestRate)
                .IsRequired()
                .HasColumnType("decimal(5, 4)");

            builder.Property(l => l.PendingAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(l => l.Status)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(l => l.ClientId)
                .IsRequired();

            // Relaciones
            builder.HasMany(l => l.AmortizationQuotas)
                   .WithOne(aq => aq.Loan)
                   .HasForeignKey(aq => aq.LoanId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
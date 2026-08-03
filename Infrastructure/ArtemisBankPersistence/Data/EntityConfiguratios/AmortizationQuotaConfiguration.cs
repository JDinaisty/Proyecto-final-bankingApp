using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class AmortizationQuotaConfiguration : IEntityTypeConfiguration<AmortizationQuota>
    {
        public void Configure(EntityTypeBuilder<AmortizationQuota> builder)
        {
            builder.ToTable("AmortizationQuotas");

            builder.Property(aq => aq.InstallmentNumber)
                .IsRequired();

            builder.Property(aq => aq.DueDate)
                .IsRequired()
                .HasColumnType("date");

            builder.Property(aq => aq.InstallmentAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(aq => aq.InterestAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(aq => aq.CapitalAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(aq => aq.PendingInstallmentAmount)
                .IsRequired()
                .HasColumnType("decimal(18, 2)");

            builder.Property(aq => aq.PaymentStatus)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(aq => aq.IsLate)
                .IsRequired()
                .HasDefaultValue(false);
        }
    }
}
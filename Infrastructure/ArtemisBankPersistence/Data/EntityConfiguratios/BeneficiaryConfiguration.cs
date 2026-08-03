using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class BeneficiaryConfiguration : IEntityTypeConfiguration<Beneficiary>
    {
        public void Configure(EntityTypeBuilder<Beneficiary> builder)
        {
            builder.ToTable("Beneficiaries");

            builder.Property(b => b.AccountNumber)
                .IsRequired()
                .HasMaxLength(9);

            builder.Property(b => b.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(b => b.LastName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(b => b.ClientId)
                .IsRequired();
        }
    }
}
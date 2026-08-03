using Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Identity.Configurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            // Opcional: Se separa en un schema "Identity" o simplemente en la tabla Users
            builder.ToTable("Users", "Identity");

            builder.HasIndex(u => u.Identification).IsUnique();

            builder.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.LastName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.Identification)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(30);

            builder.Property(u => u.IsActiveAccount)
                .IsRequired()
                .HasDefaultValue(false); // Los usuarios inician inactivos según el requerimiento

            // NOTA: Las relaciones hacia SavingsAccounts, Loans, CreditCards NO se mapean aquí 
            // ya que corresponden a otro DbContext.
        }
    }
}
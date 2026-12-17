using KRT.BANK.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KRT.BANK.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");

        builder.HasKey(account => account.Id);

        builder.Property(account => account.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(account => account.Cpf)
            .HasColumnName("CPF")
            .IsRequired()
            .HasMaxLength(14);

        builder.HasIndex(account => account.Cpf)
            .IsUnique()
            .HasDatabaseName("IX_Accounts_CPF");

        builder.Property(account => account.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
    }
}

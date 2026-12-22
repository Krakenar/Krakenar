using Krakenar.Contracts.Messages;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class RecipientConfiguration : IEntityTypeConfiguration<RecipientEntity>
{
  public void Configure(EntityTypeBuilder<RecipientEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.Recipients), Schemas.Messaging);
    builder.HasKey(x => x.RecipientId);

    builder.HasIndex(x => x.Id).IsUnique();
    builder.HasIndex(x => x.MessageId);
    builder.HasIndex(x => x.UserId);

    builder.Property(x => x.Type).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<RecipientType>());
    builder.Property(x => x.EmailAddress).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.PhoneCountryCode).HasMaxLength(Phone.CountryCodeLength);
    builder.Property(x => x.PhoneNumber).HasMaxLength(Phone.NumberMaximumLength);
    builder.Property(x => x.PhoneExtension).HasMaxLength(Phone.ExtensionMaximumLength);
    builder.Property(x => x.PhoneE164Formatted).HasMaxLength(UserConfiguration.PhoneE164FormattedMaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);

    builder.HasOne(x => x.Message).WithMany(x => x.Recipients)
      .HasForeignKey(x => x.MessageId).HasPrincipalKey(x => x.MessageId)
      .OnDelete(DeleteBehavior.Cascade);
    builder.HasOne(x => x.User).WithMany()
      .HasForeignKey(x => x.UserId).HasPrincipalKey(x => x.UserId)
      .OnDelete(DeleteBehavior.SetNull);
  }
}

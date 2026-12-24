using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class SenderConfiguration : AggregateConfiguration<SenderEntity>, IEntityTypeConfiguration<SenderEntity>
{
  public override void Configure(EntityTypeBuilder<SenderEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Senders), Schemas.Messaging);
    builder.HasKey(x => x.SenderId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.Kind);
    builder.HasIndex(x => new { x.RealmId, x.Kind, x.IsDefault });
    builder.HasIndex(x => x.EmailAddress);
    builder.HasIndex(x => x.PhoneNumber);
    builder.HasIndex(x => x.PhoneE164Formatted);
    builder.HasIndex(x => x.DisplayName);
    builder.HasIndex(x => x.Provider);

    builder.Property(x => x.Kind).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<SenderKind>());
    builder.Property(x => x.EmailAddress).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.EmailAddressNormalized).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.PhoneCountryCode).HasMaxLength(Phone.CountryCodeLength);
    builder.Property(x => x.PhoneNumber).HasMaxLength(Phone.NumberMaximumLength);
    builder.Property(x => x.PhoneExtension).HasMaxLength(Phone.ExtensionMaximumLength);
    builder.Property(x => x.PhoneE164Formatted).HasMaxLength(UserConfiguration.PhoneE164FormattedMaximumLength);
    builder.Property(x => x.DisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.Provider).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<SenderProvider>());

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

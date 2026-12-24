using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class UserConfiguration : AggregateConfiguration<UserEntity>, IEntityTypeConfiguration<UserEntity>
{
  public const int AddressFormattedMaximumLength = (Address.MaximumLength * 3) + Address.PostalCodeMaximumLength + Address.CountryCodeLength + 4; // NOTE(fpion): enough space to contain the five address components, each separated by one character.
  public const int FullNameMaximumLength = (PersonName.MaximumLength * 3) + 2; // NOTE(fpion): enough space to contain the first, middle and last names, separated by a space ' '.
  public const int PhoneE164FormattedMaximumLength = Phone.CountryCodeLength + 1 + Phone.NumberMaximumLength + 7 + Phone.ExtensionMaximumLength; // NOTE(fpion): enough space to contain the following format '{CountryCode} {Number}, ext. {Extension}'.

  public override void Configure(EntityTypeBuilder<UserEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Users), Schemas.Identity);
    builder.HasKey(x => x.UserId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.UniqueName);
    builder.HasIndex(x => new { x.RealmId, x.UniqueNameNormalized }).IsUnique();
    builder.HasIndex(x => x.HasPassword);
    builder.HasIndex(x => x.PasswordChangedOn);
    builder.HasIndex(x => x.IsDisabled);
    builder.HasIndex(x => x.DisabledOn);
    builder.HasIndex(x => x.AddressFormatted);
    builder.HasIndex(x => x.EmailAddress);
    builder.HasIndex(x => new { x.RealmId, x.EmailAddressNormalized });
    builder.HasIndex(x => x.PhoneNumber);
    builder.HasIndex(x => x.PhoneE164Formatted);
    builder.HasIndex(x => x.IsConfirmed);
    builder.HasIndex(x => x.FirstName);
    builder.HasIndex(x => x.MiddleName);
    builder.HasIndex(x => x.LastName);
    builder.HasIndex(x => x.FullName);
    builder.HasIndex(x => x.Nickname);
    builder.HasIndex(x => x.Birthdate);
    builder.HasIndex(x => x.Gender);
    builder.HasIndex(x => x.Locale);
    builder.HasIndex(x => x.TimeZone);
    builder.HasIndex(x => x.AuthenticatedOn);

    builder.Property(x => x.UniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.UniqueNameNormalized).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.PasswordHash).HasMaxLength(byte.MaxValue);
    builder.Property(x => x.PasswordChangedBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.DisabledBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.AddressStreet).HasMaxLength(Address.MaximumLength);
    builder.Property(x => x.AddressLocality).HasMaxLength(Address.MaximumLength);
    builder.Property(x => x.AddressPostalCode).HasMaxLength(Address.PostalCodeMaximumLength);
    builder.Property(x => x.AddressRegion).HasMaxLength(Address.MaximumLength);
    builder.Property(x => x.AddressCountry).HasMaxLength(Address.CountryCodeLength);
    builder.Property(x => x.AddressFormatted).HasMaxLength(AddressFormattedMaximumLength);
    builder.Property(x => x.AddressVerifiedBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.EmailAddress).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.EmailAddressNormalized).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.EmailVerifiedBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.PhoneCountryCode).HasMaxLength(Phone.CountryCodeLength);
    builder.Property(x => x.PhoneNumber).HasMaxLength(Phone.NumberMaximumLength);
    builder.Property(x => x.PhoneExtension).HasMaxLength(Phone.ExtensionMaximumLength);
    builder.Property(x => x.PhoneE164Formatted).HasMaxLength(PhoneE164FormattedMaximumLength);
    builder.Property(x => x.PhoneVerifiedBy).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.FirstName).HasMaxLength(PersonName.MaximumLength);
    builder.Property(x => x.MiddleName).HasMaxLength(PersonName.MaximumLength);
    builder.Property(x => x.LastName).HasMaxLength(PersonName.MaximumLength);
    builder.Property(x => x.FullName).HasMaxLength(FullNameMaximumLength);
    builder.Property(x => x.Nickname).HasMaxLength(PersonName.MaximumLength);
    builder.Property(x => x.Gender).HasMaxLength(Gender.MaximumLength);
    builder.Property(x => x.Locale).HasMaxLength(Locale.MaximumLength);
    builder.Property(x => x.TimeZone).HasMaxLength(TimeZone.MaximumLength);
    builder.Property(x => x.Picture).HasMaxLength(Url.MaximumLength);
    builder.Property(x => x.Profile).HasMaxLength(Url.MaximumLength);
    builder.Property(x => x.Website).HasMaxLength(Url.MaximumLength);

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

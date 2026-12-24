using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Templates;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class MessageConfiguration : AggregateConfiguration<MessageEntity>, IEntityTypeConfiguration<MessageEntity>
{
  public override void Configure(EntityTypeBuilder<MessageEntity> builder)
  {
    base.Configure(builder);

    builder.ToTable(nameof(KrakenarContext.Messages), Schemas.Messaging);
    builder.HasKey(x => x.MessageId);

    builder.HasIndex(x => new { x.RealmId, x.Id }).IsUnique();
    builder.HasIndex(x => x.SenderId);
    builder.HasIndex(x => x.TemplateId);
    builder.HasIndex(x => x.Subject);
    builder.HasIndex(x => x.IsDemo);
    builder.HasIndex(x => x.ScheduledOn);
    builder.HasIndex(x => x.Status);
    builder.HasIndex(x => new { x.Status, x.ScheduledOn });

    builder.Property(x => x.SenderEmailAddress).HasMaxLength(Email.MaximumLength);
    builder.Property(x => x.SenderPhoneCountryCode).HasMaxLength(Phone.CountryCodeLength);
    builder.Property(x => x.SenderPhoneNumber).HasMaxLength(Phone.NumberMaximumLength);
    builder.Property(x => x.SenderPhoneExtension).HasMaxLength(Phone.ExtensionMaximumLength);
    builder.Property(x => x.SenderPhoneE164Formatted).HasMaxLength(UserConfiguration.PhoneE164FormattedMaximumLength);
    builder.Property(x => x.SenderDisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.SenderProvider).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<SenderProvider>());
    builder.Property(x => x.TemplateUniqueName).HasMaxLength(UniqueName.MaximumLength);
    builder.Property(x => x.TemplateDisplayName).HasMaxLength(DisplayName.MaximumLength);
    builder.Property(x => x.RequestedLocale).HasMaxLength(Locale.MaximumLength);
    builder.Property(x => x.ResolvedLocale).HasMaxLength(Locale.MaximumLength);
    builder.Property(x => x.Subject).HasMaxLength(TemplateSubject.MaximumLength);
    builder.Property(x => x.BodyType).HasMaxLength(TemplateConfiguration.ContentTypeMaximumLength);
    builder.Property(x => x.Status).HasMaxLength(byte.MaxValue).HasConversion(new EnumToStringConverter<MessageStatus>());

    builder.HasOne(x => x.Realm).WithMany()
      .HasForeignKey(x => x.RealmId).HasPrincipalKey(x => x.RealmId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne(x => x.Sender).WithMany()
      .HasForeignKey(x => x.SenderId).HasPrincipalKey(x => x.SenderId)
      .OnDelete(DeleteBehavior.SetNull);
    builder.HasOne(x => x.Template).WithMany()
      .HasForeignKey(x => x.TemplateId).HasPrincipalKey(x => x.TemplateId)
      .OnDelete(DeleteBehavior.SetNull);
  }
}

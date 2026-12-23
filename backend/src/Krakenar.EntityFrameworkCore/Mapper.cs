using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Templates;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields;
using Krakenar.Core.Senders;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore;

internal sealed class Mapper
{
  private readonly Dictionary<ActorId, ActorDto> _actors = [];
  private readonly ActorDto _system = new();

  public Mapper()
  {
  }

  public Mapper(IEnumerable<KeyValuePair<ActorId, ActorDto>> actors)
  {
    foreach (KeyValuePair<ActorId, ActorDto> actor in actors)
    {
      _actors[actor.Key] = actor.Value;
    }
    _actors[ActorId.System] = _system;
  }

  public static ActorDto ToActor(ActorEntity source) => new()
  {
    RealmId = source.Realm?.Id,
    Id = source.Id,
    Type = source.Type,
    IsDeleted = source.IsDeleted,
    DisplayName = source.DisplayName,
    EmailAddress = source.EmailAddress,
    PictureUrl = source.PictureUrl
  };

  public ApiKeyDto ToApiKey(ApiKeyEntity source)
  {
    ApiKeyDto destination = new()
    {
      DisplayName = source.DisplayName,
      Description = source.Description,
      ExpiresOn = source.ExpiresOn?.AsUniversalTime(),
      AuthenticatedOn = source.AuthenticatedOn?.AsUniversalTime(),
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };

    foreach (ApiKeyRoleEntity entity in source.Roles)
    {
      RoleEntity role = entity.Role ?? throw new ArgumentException("The role is required.", nameof(source));
      destination.Roles.Add(ToRole(role));
    }

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public ContentDto ToContent(ContentEntity source)
  {
    ContentTypeEntity contentType = source.ContentType ?? throw new ArgumentException("The content type is required.", nameof(source));
    ContentDto destination = new()
    {
      ContentType = ToContentType(contentType)
    };

    ContentLocaleEntity invariant = source.Locales.Single(x => x.LanguageId is null);
    destination.Invariant = ToContentLocale(invariant);

    foreach (ContentLocaleEntity locale in source.Locales.Where(x => x.LanguageId.HasValue).OrderBy(x => x.Language!.Code))
    {
      destination.Locales.Add(ToContentLocale(locale));
    }

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public ContentLocaleDto ToContentLocale(ContentLocaleEntity source)
  {
    ContentLocaleDto destination = new()
    {
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      FieldValues = FieldValuesSerializer.Deserialize(source.FieldValues),
      Version = source.Version,
      CreatedBy = FindActor(source.CreatedBy is null ? null : new ActorId(source.CreatedBy)),
      CreatedOn = source.CreatedOn.AsUniversalTime(),
      UpdatedBy = FindActor(source.UpdatedBy is null ? null : new ActorId(source.UpdatedBy)),
      UpdatedOn = source.UpdatedOn.AsUniversalTime(),
      IsPublished = source.IsPublished,
      PublishedVersion = source.PublishedVersion,
      PublishedBy = TryFindActor(source.PublishedBy),
      PublishedOn = source.PublishedOn?.AsUniversalTime()
    };

    if (source.Language is not null)
    {
      destination.Language = ToLanguage(source.Language);
    }

    return destination;
  }

  public ContentLocaleDto ToSearchContentLocale(ContentLocaleEntity source)
  {
    ContentEntity content = source.Content ?? throw new ArgumentException("The content is required.", nameof(source));

    ContentLocaleDto destination = ToContentLocale(source);
    destination.Content = ToContentSummary(content);
    return destination;
  }

  public ContentDto ToContentSummary(ContentEntity source)
  {
    ContentTypeEntity contentType = source.ContentType ?? throw new ArgumentException("The content type is required.", nameof(source));

    ContentDto destination = new()
    {
      ContentType = ToContentType(contentType)
    };

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public ContentTypeDto ToContentType(ContentTypeEntity source)
  {
    ContentTypeDto destination = new()
    {
      IsInvariant = source.IsInvariant,
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description
    };

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    foreach (FieldDefinitionEntity field in source.Fields.OrderBy(x => x.Order))
    {
      destination.Fields.Add(ToFieldDefinition(field));
    }
    destination.FieldCount = source.FieldCount;

    MapAggregate(source, destination);

    return destination;
  }

  public FieldDefinitionDto ToFieldDefinition(FieldDefinitionEntity source)
  {
    FieldTypeEntity fieldType = source.FieldType ?? throw new ArgumentException("The field type is required.", nameof(source));
    FieldDefinitionDto destination = new()
    {
      Id = source.Id,
      Order = source.Order,
      FieldType = ToFieldType(fieldType),
      IsInvariant = source.IsInvariant,
      IsRequired = source.IsRequired,
      IsIndexed = source.IsIndexed,
      IsUnique = source.IsUnique,
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Placeholder = source.Placeholder
    };

    return destination;
  }

  public FieldTypeDto ToFieldType(FieldTypeEntity source)
  {
    FieldTypeDto destination = new()
    {
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      DataType = source.DataType
    };

    if (source.Settings is not null)
    {
      switch (source.DataType)
      {
        case DataType.Boolean:
          destination.Boolean = JsonSerializer.Deserialize<BooleanSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Boolean settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.DateTime:
          destination.DateTime = JsonSerializer.Deserialize<DateTimeSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The DateTime settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.Number:
          destination.Number = JsonSerializer.Deserialize<NumberSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Number settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.RelatedContent:
          destination.RelatedContent = JsonSerializer.Deserialize<RelatedContentSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The RelatedContent settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.RichText:
          destination.RichText = JsonSerializer.Deserialize<RichTextSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The RichText settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.Select:
          destination.Select = JsonSerializer.Deserialize<SelectSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Select settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.String:
          destination.String = JsonSerializer.Deserialize<StringSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The String settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.Tags:
          destination.Tags = JsonSerializer.Deserialize<TagsSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Tags settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        default:
          throw new DataTypeNotSupportedException(source.DataType);
      }
    }

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public LanguageDto ToLanguage(LanguageEntity source)
  {
    LanguageDto destination = new()
    {
      IsDefault = source.IsDefault,
      Locale = new LocaleDto(source.Code),
      Translations = TranslationsSerializer.Deserialize(source.Translations)
    };

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public MessageDto ToMessage(MessageEntity source)
  {
    MessageDto destination = new()
    {
      IgnoreUserLocale = source.IgnoreUserLocale,
      RequestedLocale = source.RequestedLocale is null ? null : new LocaleDto(source.RequestedLocale),
      ResolvedLocale = new LocaleDto(source.ResolvedLocale),
      Variables = MessageSerializer.DeserializeVariables(source.Variables),
      Subject = source.Subject,
      IsDemo = source.IsDemo,
      IsDryRun = source.IsDryRun,
      ScheduledOn = source.ScheduledOn.AsUniversalTime(),
      Status = source.Status,
      ResultData = MessageSerializer.DeserializeResultData(source.ResultData)
    };
    destination.Recipients.AddRange(source.Recipients.Select(ToRecipient));
    destination.Body.Type = source.BodyType;
    destination.Body.Text = source.BodyText;

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    SenderEntity? sender = source.Sender;
    if (sender is not null)
    {
      destination.Sender.Id = sender.Id;
      destination.Sender.IsDefault = sender.IsDefault;
    }
    else if (source.SenderId.HasValue)
    {
      throw new ArgumentException("The sender is required.", nameof(source));
    }
    if (source.SenderEmailAddress is not null)
    {
      destination.Sender.Kind = SenderKind.Email;
      destination.Sender.Email = new EmailDto(source.SenderEmailAddress);
    }
    else if (source.SenderPhoneNumber is not null && source.SenderPhoneE164Formatted is not null)
    {
      destination.Sender.Kind = SenderKind.Phone;
      destination.Sender.Phone = new PhoneDto(source.SenderPhoneCountryCode, source.SenderPhoneNumber, source.SenderPhoneExtension, source.SenderPhoneE164Formatted);
    }
    destination.Sender.DisplayName = source.SenderDisplayName;
    destination.Sender.Provider = source.SenderProvider;

    TemplateEntity? template = source.Template;
    if (template is not null)
    {
      destination.Template.Id = template.Id;
    }
    else if (source.TemplateId.HasValue)
    {
      throw new ArgumentException("The template is required.", nameof(source));
    }
    destination.Template.UniqueName = template?.UniqueName ?? source.TemplateUniqueName;
    destination.Template.DisplayName = template?.DisplayName ?? source.TemplateDisplayName;

    MapAggregate(source, destination);

    return destination;
  }

  public OneTimePasswordDto ToOneTimePassword(OneTimePasswordEntity source)
  {
    OneTimePasswordDto destination = new()
    {
      ExpiresOn = source.ExpiresOn?.AsUniversalTime(),
      MaximumAttempts = source.MaximumAttempts,
      AttemptCount = source.AttemptCount,
      HasValidationSucceeded = source.HasValidationSucceeded,
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    if (source.User is not null)
    {
      destination.User = ToUser(source.User);
    }
    else if (source.UserId.HasValue)
    {
      throw new ArgumentException("The user is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public PublishedContentDto ToPublishedContent(IEnumerable<PublishedContentEntity> sources)
  {
    PublishedContentDto destination = new();

    HashSet<Guid> ids = new(capacity: sources.Count());
    foreach (PublishedContentEntity source in sources)
    {
      ContentEntity content = source.Content ?? throw new ArgumentException("The content is required.", nameof(sources));
      ids.Add(content.Id);

      PublishedContentLocaleDto locale = ToPublishedContentLocale(source);
      if (source.LanguageId.HasValue)
      {
        destination.Locales.Add(locale);
      }
      else
      {
        destination.Invariant = locale;
      }
    }
    destination.Id = ids.Single();

    return destination;
  }

  public PublishedContentLocaleDto ToPublishedContentLocale(PublishedContentEntity source) => new()
  {
    UniqueName = source.UniqueName,
    DisplayName = source.DisplayName,
    Description = source.Description,
    FieldValues = FieldValuesSerializer.Deserialize(source.FieldValues),
    Version = source.Version,
    PublishedBy = FindActor(source.PublishedBy),
    PublishedOn = source.PublishedOn.AsUniversalTime()
  };

  public RealmDto ToRealm(RealmEntity source)
  {
    RealmDto destination = new()
    {
      UniqueSlug = source.UniqueSlug,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Url = source.Url,
      SigningKeyChangedBy = FindActor(source.SigningKeyChangedBy),
      SigningKeyChangedOn = source.SigningKeyChangedOn.AsUniversalTime(),
      RequireUniqueEmail = source.RequireUniqueEmail,
      RequireConfirmedAccount = source.RequireConfirmedAccount,
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };
    destination.UniqueNameSettings.AllowedCharacters = source.AllowedUniqueNameCharacters;
    destination.PasswordSettings.RequiredLength = source.RequiredPasswordLength;
    destination.PasswordSettings.RequiredUniqueChars = source.RequiredPasswordUniqueChars;
    destination.PasswordSettings.RequireNonAlphanumeric = source.PasswordsRequireNonAlphanumeric;
    destination.PasswordSettings.RequireLowercase = source.PasswordsRequireLowercase;
    destination.PasswordSettings.RequireUppercase = source.PasswordsRequireUppercase;
    destination.PasswordSettings.RequireDigit = source.PasswordsRequireDigit;
    destination.PasswordSettings.HashingStrategy = source.PasswordHashingStrategy;

    MapAggregate(source, destination);

    return destination;
  }

  public RecipientDto ToRecipient(RecipientEntity source)
  {
    RecipientDto destination = new()
    {
      Id = source.Id,
      Type = source.Type,
      DisplayName = source.DisplayName
    };

    if (source.EmailAddress is not null)
    {
      destination.Email = new EmailDto(source.EmailAddress);
    }
    if (source.PhoneNumber is not null && source.PhoneE164Formatted is not null)
    {
      destination.Phone = new PhoneDto(source.PhoneCountryCode, source.PhoneNumber, source.PhoneExtension, source.PhoneE164Formatted);
    }

    UserEntity? user = source.User;
    if (user is not null)
    {
      destination.UserId = user.Id;
      destination.PictureUrl = user.Picture;
    }
    else if (source.UserId.HasValue)
    {
      throw new ArgumentException("The user is required.", nameof(source));
    }
    destination.Type = source.Type;
    if (source.EmailAddress is not null)
    {
      destination.Email = new EmailDto(source.EmailAddress);
    }
    if (source.PhoneNumber is not null && source.PhoneE164Formatted is not null)
    {
      destination.Phone = new PhoneDto(source.PhoneCountryCode, source.PhoneNumber, source.PhoneExtension, source.PhoneE164Formatted);
    }
    destination.DisplayName = source.DisplayName;

    return destination;
  }

  public RoleDto ToRole(RoleEntity source)
  {
    RoleDto destination = new()
    {
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public SenderDto ToSender(SenderEntity source)
  {
    SenderDto destination = new()
    {
      Kind = source.Kind,
      IsDefault = source.IsDefault,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Provider = source.Provider
    };

    if (source.EmailAddress is not null)
    {
      destination.Email = new EmailDto(source.EmailAddress);
    }
    if (source.PhoneNumber is not null && source.PhoneE164Formatted is not null)
    {
      destination.Phone = new PhoneDto(source.PhoneCountryCode, source.PhoneNumber, source.PhoneExtension, source.PhoneE164Formatted);
    }

    if (source.Settings is not null)
    {
      switch (source.Provider)
      {
        case SenderProvider.Mailgun:
          destination.Mailgun = JsonSerializer.Deserialize<MailgunSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Mailgun settings for sender 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case SenderProvider.SendGrid:
          destination.SendGrid = JsonSerializer.Deserialize<SendGridSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The SendGrid settings for sender 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case SenderProvider.SmtpProvider:
          destination.SmtpProvider = JsonSerializer.Deserialize<SmtpProviderSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The SMTP provider settings for sender 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case SenderProvider.Twilio:
          destination.Twilio = JsonSerializer.Deserialize<TwilioSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Twilio settings for sender 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        default:
          throw new SenderProviderNotSupportedException(source.Provider);
      }
    }

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public SessionDto ToSession(SessionEntity source)
  {
    UserEntity user = source.User ?? throw new ArgumentException("The user is required.", nameof(source));
    SessionDto destination = new()
    {
      User = ToUser(user),
      IsPersistent = source.IsPersistent,
      IsActive = source.IsActive,
      SignedOutBy = TryFindActor(source.SignedOutBy),
      SignedOutOn = source.SignedOutOn?.AsUniversalTime(),
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };

    MapAggregate(source, destination);

    return destination;
  }

  public TemplateDto ToTemplate(TemplateEntity source)
  {
    TemplateDto destination = new()
    {
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Subject = source.Subject
    };
    destination.Content.Type = source.ContentType;
    destination.Content.Text = source.ContentText;

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  public UserDto ToUser(UserEntity source)
  {
    UserDto destination = new()
    {
      UniqueName = source.UniqueName,
      HasPassword = source.HasPassword,
      PasswordChangedBy = TryFindActor(source.PasswordChangedBy),
      PasswordChangedOn = source.PasswordChangedOn?.AsUniversalTime(),
      IsDisabled = source.IsDisabled,
      DisabledBy = TryFindActor(source.DisabledBy),
      DisabledOn = source.DisabledOn?.AsUniversalTime(),
      IsConfirmed = source.IsConfirmed,
      FirstName = source.FirstName,
      MiddleName = source.MiddleName,
      LastName = source.LastName,
      FullName = source.FullName,
      Nickname = source.Nickname,
      Birthdate = source.Birthdate?.AsUniversalTime(),
      Gender = source.Gender,
      Locale = source.Locale is null ? null : new LocaleDto(source.Locale),
      TimeZone = source.TimeZone,
      Picture = source.Picture,
      Profile = source.Profile,
      Website = source.Website,
      AuthenticatedOn = source.AuthenticatedOn?.AsUniversalTime(),
      CustomAttributes = CustomAttributesSerializer.Deserialize(source.CustomAttributes)
    };

    if (source.AddressStreet is not null && source.AddressLocality is not null && source.AddressCountry is not null && source.AddressFormatted is not null)
    {
      destination.Address = new AddressDto(source.AddressStreet, source.AddressLocality, source.AddressPostalCode, source.AddressRegion, source.AddressCountry, source.AddressFormatted)
      {
        IsVerified = source.IsAddressVerified,
        VerifiedBy = TryFindActor(source.AddressVerifiedBy),
        VerifiedOn = source.AddressVerifiedOn?.AsUniversalTime()
      };
    }
    if (source.EmailAddress is not null)
    {
      destination.Email = new EmailDto(source.EmailAddress)
      {
        IsVerified = source.IsEmailVerified,
        VerifiedBy = TryFindActor(source.EmailVerifiedBy),
        VerifiedOn = source.EmailVerifiedOn?.AsUniversalTime()
      };
    }
    if (source.PhoneNumber is not null && source.PhoneE164Formatted is not null)
    {
      destination.Phone = new PhoneDto(source.PhoneCountryCode, source.PhoneNumber, source.PhoneExtension, source.PhoneE164Formatted)
      {
        IsVerified = source.IsPhoneVerified,
        VerifiedBy = TryFindActor(source.PhoneVerifiedBy),
        VerifiedOn = source.PhoneVerifiedOn?.AsUniversalTime()
      };
    }

    foreach (UserIdentifierEntity identifier in source.Identifiers)
    {
      destination.CustomIdentifiers[identifier.Key] = identifier.Value;
    }

    foreach (UserRoleEntity entity in source.Roles)
    {
      RoleEntity role = entity.Role ?? throw new ArgumentException("The role is required.", nameof(source));
      destination.Roles.Add(ToRole(role));
    }

    if (source.Realm is not null)
    {
      destination.Realm = ToRealm(source.Realm);
    }
    else if (source.RealmId.HasValue)
    {
      throw new ArgumentException("The realm is required.", nameof(source));
    }

    MapAggregate(source, destination);

    return destination;
  }

  private void MapAggregate(AggregateEntity source, IAggregateDto destination)
  {
    destination.Id = EntityKey.Parse(source.StreamId).Id;
    destination.Version = source.Version;

    destination.CreatedBy = FindActor(source.CreatedBy);
    destination.CreatedOn = source.CreatedOn.AsUniversalTime();

    destination.UpdatedBy = FindActor(source.UpdatedBy);
    destination.UpdatedOn = source.UpdatedOn.AsUniversalTime();
  }

  private ActorDto FindActor(string? value) => FindActor(value is null ? null : new ActorId(value));
  private ActorDto FindActor(ActorId? id) => TryFindActor(id) ?? _system;
  private ActorDto? TryFindActor(string? value) => TryFindActor(value is null ? null : new ActorId(value));
  private ActorDto? TryFindActor(ActorId? id) => id is null ? null : _actors.GetValueOrDefault(id);
}

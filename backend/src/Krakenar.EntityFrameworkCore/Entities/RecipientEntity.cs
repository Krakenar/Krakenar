using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Messages;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class RecipientEntity
{
  public int RecipientId { get; private set; }
  public Guid Id { get; private set; }

  public MessageEntity? Message { get; private set; }
  public int MessageId { get; private set; }

  public RecipientType Type { get; private set; }

  public string? EmailAddress { get; private set; }
  public string? PhoneCountryCode { get; private set; }
  public string? PhoneNumber { get; private set; }
  public string? PhoneExtension { get; private set; }
  public string? PhoneE164Formatted { get; private set; }
  public string? DisplayName { get; private set; }

  public UserEntity? User { get; private set; }
  public int? UserId { get; private set; }

  public RecipientEntity(Recipient recipient, int? userId, Guid? id = null)
  {
    Id = id ?? Guid.NewGuid();

    Type = recipient.Type;

    EmailAddress = recipient.Email?.Address;
    PhoneCountryCode = recipient.Phone?.CountryCode;
    PhoneNumber = recipient.Phone?.Number;
    PhoneExtension = recipient.Phone?.Extension;
    PhoneE164Formatted = recipient.Phone?.FormatToE164();
    DisplayName = recipient.DisplayName?.Value;

    UserId = userId;
  }

  private RecipientEntity()
  {
  }

  public override bool Equals(object? obj) => obj is RecipientEntity recipient && recipient.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}

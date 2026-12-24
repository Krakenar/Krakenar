using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.Core.Messages;

public sealed record Recipient
{
  public RecipientType Type { get; }

  public Email? Email { get; }
  public Phone? Phone { get; }
  public DisplayName? DisplayName { get; }

  public UserId? UserId { get; }

  [JsonIgnore]
  public User? User { get; private set; }

  public Recipient(RecipientType type = RecipientType.To, Email? email = null, Phone? phone = null, DisplayName? displayName = null, UserId? userId = null)
  {
    Type = type;

    Email = email;
    Phone = phone;
    DisplayName = displayName;

    UserId = userId;

    new Validator().ValidateAndThrow(this);
  }

  public static Recipient Create(User user, RecipientType type = RecipientType.To)
  {
    DisplayName displayName = new(user.FullName is null ? user.UniqueName.Value : user.FullName.Truncate(DisplayName.MaximumLength));
    return new Recipient(type, user.Email, user.Phone, displayName, user.Id)
    {
      User = user
    };
  }

  private sealed class Validator : AbstractValidator<Recipient>
  {
    public Validator()
    {
      RuleFor(x => x.Type).IsInEnum();

      RuleFor(x => x).Must(recipient => recipient.Email is not null || recipient.Phone is not null)
        .WithErrorCode("RecipientValidator")
        .WithMessage(r => $"At least one of the following must be specified: {nameof(r.Email)}, {nameof(r.Phone)}.");

      When(x => x.User is not null, () => RuleFor(x => x.UserId).NotNull());
    }
  }
}

using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class RecipientTests
{
  [Fact(DisplayName = "ctor: it should create a recipient with email and optional display name.")]
  public void Given_EmailRecipient_When_Constructed_Then_Created()
  {
    Email email = new("ada@example.com");
    DisplayName displayName = new("Ada Lovelace");

    Recipient recipient = new(RecipientType.Bcc, email, displayName: displayName);

    Assert.Equal(RecipientType.Bcc, recipient.Type);
    Assert.Equal(email, recipient.Email);
    Assert.Null(recipient.Phone);
    Assert.Equal(displayName, recipient.DisplayName);
    Assert.Null(recipient.UserId);
    Assert.Null(recipient.User);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when Type is invalid.")]
  public void Given_InvalidType_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(
      () => new Recipient((RecipientType)999, new Email("ada@example.com")));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Recipient.Type) && e.ErrorCode == "EnumValidator");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when neither Email nor Phone is provided.")]
  public void Given_NoContact_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Recipient());

    Assert.Contains(exception.Errors, e => e.ErrorCode == "RecipientValidator");
  }

  [Fact(DisplayName = "Create: it should build a recipient from a user email and truncated full name.")]
  public void Given_UserWithEmailAndFullName_When_Create_Then_RecipientCreated()
  {
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .WithFirstName(new string('A', 200))
      .WithLastName(new string('B', 200))
      .Build();

    Assert.True(user.FullName!.Length > DisplayName.MaximumLength);

    Recipient recipient = Recipient.Create(user, RecipientType.CC);

    Assert.Equal(RecipientType.CC, recipient.Type);
    Assert.Equal(user.Email, recipient.Email);
    Assert.Equal(user.Phone, recipient.Phone);
    Assert.Equal(user.Id, recipient.UserId);
    Assert.NotNull(recipient.DisplayName);
    Assert.Equal(DisplayName.MaximumLength, recipient.DisplayName.Value.Length);
  }

  [Fact(DisplayName = "Create: it should use UniqueName when the user has no full name.")]
  public void Given_UserWithoutFullName_When_Create_Then_DisplayNameFromUniqueName()
  {
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .Build();

    Recipient recipient = Recipient.Create(user);

    Assert.Equal(RecipientType.To, recipient.Type);
    Assert.Equal("ada", recipient.DisplayName?.Value);
    Assert.Equal(user.Id, recipient.UserId);
  }
}

using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageSenderTests
{
  [Fact(DisplayName = "Create: it should snapshot an email sender without the phone contact.")]
  public void Given_EmailSender_When_Create_Then_EmailSnapshot()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"), isDefault: true);
    sender.Update(new Optional<DisplayName>(new DisplayName("Acme")), description: null);

    MessageSender summary = MessageSender.Create(sender);

    Assert.Equal(sender.Id, summary.Id);
    Assert.True(summary.IsDefault);
    Assert.Equal(sender.Email, summary.Email);
    Assert.Null(summary.Phone);
    Assert.Equal(sender.DisplayName, summary.DisplayName);
    Assert.Equal(sender.Provider, summary.Provider);
  }

  [Fact(DisplayName = "Create: it should snapshot a phone sender without the email contact.")]
  public void Given_PhoneSender_When_Create_Then_PhoneSnapshot()
  {
    Sender sender = new(SenderId.NewId(null), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "token"));
    MessageSender summary = MessageSender.Create(sender);

    Assert.Equal(sender.Id, summary.Id);
    Assert.False(summary.IsDefault);
    Assert.Null(summary.Email);
    Assert.Equal(sender.Phone, summary.Phone);
    Assert.Equal(SenderProvider.Twilio, summary.Provider);
  }

  [Fact(DisplayName = "Equals: it should compare by sender Id only.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    SenderId id = SenderId.NewId(null);
    MessageSender left = new(id, isDefault: false, new Email("a@example.com"), phone: null, displayName: null, SenderProvider.SendGrid);
    MessageSender right = new(id, isDefault: true, email: null, new Phone("+15145550199", "CA"), new DisplayName("Other"), SenderProvider.Twilio);

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should return false for different Ids or non-MessageSender.")]
  public void Given_DifferentIdOrType_When_Equals_Then_False()
  {
    MessageSender sender = new(SenderId.NewId(null), isDefault: false, new Email("a@example.com"), phone: null, displayName: null, SenderProvider.SendGrid);

    Assert.False(sender.Equals(new MessageSender(SenderId.NewId(null), false, null, null, null, SenderProvider.SendGrid)));
    Assert.False(sender.Equals(new object()));
    Assert.False(sender.Equals(null));
  }

  [Fact(DisplayName = "ToString: it should include display name and email when both are set.")]
  public void Given_DisplayNameAndEmail_When_ToString_Then_Formatted()
  {
    SenderId id = SenderId.NewId(null);
    MessageSender sender = new(id, isDefault: false, new Email("ada@example.com"), phone: null, new DisplayName("Ada"), SenderProvider.SendGrid);

    string value = sender.ToString();

    Assert.Contains("Ada <", value);
    Assert.Contains("ada@example.com", value);
    Assert.Contains(id.ToString(), value);
  }

  [Fact(DisplayName = "ToString: it should fall back to phone when email is absent.")]
  public void Given_PhoneOnly_When_ToString_Then_UsesPhone()
  {
    Phone phone = new("+15145550100", "CA");
    MessageSender sender = new(SenderId.NewId(null), isDefault: false, email: null, phone, displayName: null, SenderProvider.Twilio);

    string value = sender.ToString();

    Assert.Contains(phone.ToString(), value);
    Assert.DoesNotContain("<", value);
  }
}

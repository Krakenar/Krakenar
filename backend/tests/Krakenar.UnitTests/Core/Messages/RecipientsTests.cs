using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class RecipientsTests
{
  [Fact(DisplayName = "ctor: it should partition recipients into To, CC, and Bcc buckets.")]
  public void Given_MixedRecipients_When_Constructed_Then_Partitioned()
  {
    Recipient to1 = new(RecipientType.To, new Email("to1@example.com"));
    Recipient to2 = new(RecipientType.To, new Email("to2@example.com"));
    Recipient cc = new(RecipientType.CC, new Email("cc@example.com"));
    Recipient bcc = new(RecipientType.Bcc, new Email("bcc@example.com"));

    Recipients recipients = new([to1, cc, bcc, to2]);

    Assert.Equal([to1, to2], recipients.To);
    Assert.Equal([cc], recipients.CC);
    Assert.Equal([bcc], recipients.Bcc);
  }

  [Fact(DisplayName = "ctor: it should allow empty buckets when only some recipient types are provided.")]
  public void Given_OnlyToRecipients_When_Constructed_Then_OtherBucketsEmpty()
  {
    Recipient to = new(RecipientType.To, new Email("to@example.com"));

    Recipients recipients = new([to]);

    Assert.Equal([to], recipients.To);
    Assert.Empty(recipients.CC);
    Assert.Empty(recipients.Bcc);
  }

  [Fact(DisplayName = "ctor: it should create one message-worth of To recipients and keep CC/Bcc shared.")]
  public void Given_MultipleToWithCc_When_Constructed_Then_CountsMatch()
  {
    List<Recipient> list =
    [
      new(RecipientType.To, new Email("a@example.com")),
      new(RecipientType.To, new Email("b@example.com")),
      new(RecipientType.CC, new Email("c@example.com"))
    ];

    Recipients recipients = new(list);

    Assert.Equal(2, recipients.To.Count);
    Assert.Single(recipients.CC);
    Assert.Empty(recipients.Bcc);
  }
}

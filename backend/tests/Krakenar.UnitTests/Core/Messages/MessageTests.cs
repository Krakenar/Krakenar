using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Messages.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "Constructor: it should create a message and raise MessageCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_MessageCreated()
  {
    MessageId id = MessageId.NewId(realmId: null);
    Sender sender = CreateEmailSender(realmId: null);
    Template template = CreateTemplate(realmId: null);
    DateTime createdOn = new(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc);

    Message message = new(id, sender, template, ignoreUserLocale: true, isDemo: true, createdOn);

    Assert.Equal(id, message.Id);
    Assert.Null(message.RealmId);
    Assert.Equal(id.EntityId, message.EntityId);
    Assert.True(message.IgnoreUserLocale);
    Assert.True(message.IsDemo);
    Assert.Equal(MessageStatus.Unsent, message.Status);
    Assert.False(message.IsDeleted);
    Assert.Equal(1, message.Version);
    Assert.Equal(createdOn, message.CreatedOn);
    Assert.Equal(createdOn, message.UpdatedOn);

    MessageCreated @event = Assert.IsType<MessageCreated>(Assert.Single(message.Changes));
    Assert.True(@event.IgnoreUserLocale);
    Assert.True(@event.IsDemo);

    EntityKey key = message.GetEntityKey();
    Assert.Equal(Message.EntityType, key.Type);
    Assert.Equal(id.EntityId, key.Id);
    Assert.Equal(id.RealmId, key.RealmId);
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the sender belongs to another realm.")]
  public void Given_DifferentRealmSender_When_Constructed_Then_RealmMismatchException()
  {
    RealmId messageRealm = RealmId.NewId();
    RealmId senderRealm = RealmId.NewId();

    Assert.Throws<RealmMismatchException>(() => new Message(
      MessageId.NewId(messageRealm),
      CreateEmailSender(senderRealm),
      CreateTemplate(messageRealm)));
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the template belongs to another realm.")]
  public void Given_DifferentRealmTemplate_When_Constructed_Then_RealmMismatchException()
  {
    RealmId messageRealm = RealmId.NewId();
    RealmId templateRealm = RealmId.NewId();

    Assert.Throws<RealmMismatchException>(() => new Message(
      MessageId.NewId(messageRealm),
      CreateEmailSender(messageRealm),
      CreateTemplate(templateRealm)));
  }

  [Fact(DisplayName = "Delete: it should delete the message once and ignore subsequent calls.")]
  public void Given_Message_When_Delete_Then_DeletedOnce()
  {
    Message message = new(
      MessageId.NewId(null),
      CreateEmailSender(null),
      CreateTemplate(null));
    message.ClearChanges();
    DateTime deletedOn = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    message.Delete(deletedOn);
    Assert.True(message.IsDeleted);
    Assert.Equal(2, message.Version);
    Assert.Equal(deletedOn, message.UpdatedOn);
    Assert.IsType<MessageDeleted>(Assert.Single(message.Changes));

    message.ClearChanges();
    message.Delete();
    Assert.True(message.IsDeleted);
    Assert.Equal(2, message.Version);
    Assert.Empty(message.Changes);
  }

  private Sender CreateEmailSender(RealmId? realmId)
    => new(SenderId.NewId(realmId), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));

  private Template CreateTemplate(RealmId? realmId)
    => new(TemplateId.NewId(realmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
}

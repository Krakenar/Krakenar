using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class MessageProcessorTests : IDisposable
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IMessageRepository> _messageRepository = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();
  private readonly Mock<IMessageClient> _client = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageProcessor _processor;

  public MessageProcessorTests()
  {
    _cancellationToken = default;
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Http:TimeoutSeconds"] = "15",
        ["Smtp:TimeoutSeconds"] = "30"
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddHttpClient();
    services.AddSingleton(_messageRepository.Object);
    services.AddSingleton(_senderRepository.Object);
    services.AddKrakenarInfrastructure();
    services.AddKeyedSingleton(SenderProvider.SendGrid, _client.Object);
    _serviceProvider = services.BuildServiceProvider();
    _processor = _serviceProvider.GetRequiredService<IMessageProcessor>();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "ProcessAsync: it should send a pending message and mark it as succeeded.")]
  public async Task Given_PendingMessage_When_ProcessAsync_Then_Succeeded()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    Dictionary<string, string> providerData = new() { ["id"] = "sg-1" };
    List<MessageStatus> savedStatuses = [];

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ReturnsAsync(providerData);
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken))
      .Callback<Message, CancellationToken>((saved, _) => savedStatuses.Add(saved.Status))
      .Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal([MessageStatus.Processing, MessageStatus.Succeeded], savedStatuses);
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal("sg-1", message.ResultData["id"]);
    _client.Verify(x => x.SendAsync(message, sender, _cancellationToken), Times.Once);
    _messageRepository.Verify(x => x.SaveAsync(message, _cancellationToken), Times.Exactly(2));
  }

  [Fact(DisplayName = "ProcessAsync: it should leave the current activity unset when sending succeeds.")]
  public async Task Given_PendingMessage_When_ProcessAsync_Then_CurrentActivityUnset()
  {
    using ActivityCollector collector = new();
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ReturnsAsync(new Dictionary<string, string>());
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    using (KrakenarActivity.Start("SendMessagesJob"))
    {
      await _processor.ProcessAsync(message.Id, _cancellationToken);
    }

    Activity recorded = collector.Single("SendMessagesJob");
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal(ActivityStatusCode.Unset, recorded.Status);
  }

  [Fact(DisplayName = "ProcessAsync: it should skip sending when the message is a dry run.")]
  public async Task Given_DryRunMessage_When_ProcessAsync_Then_SucceededWithoutClient()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender, isDryRun: true);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Empty(message.ResultData);
    _client.Verify(x => x.SendAsync(It.IsAny<Message>(), It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should do nothing when the message does not exist.")]
  public async Task Given_MissingMessage_When_ProcessAsync_Then_NoSave()
  {
    MessageId messageId = MessageId.NewId(realmId: null);
    _messageRepository.Setup(x => x.LoadAsync(messageId, _cancellationToken)).ReturnsAsync((Message?)null);

    await _processor.ProcessAsync(messageId, _cancellationToken);

    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
    _senderRepository.Verify(x => x.LoadAsync(It.IsAny<SenderId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should do nothing when the message is deleted.")]
  public async Task Given_DeletedMessage_When_ProcessAsync_Then_NoSave()
  {
    Message message = CreateMessage(CreateEmailSender());
    message.Delete();
    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Pending, message.Status);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "ProcessAsync: it should do nothing when the message is not pending.")]
  [InlineData(MessageStatus.Processing)]
  [InlineData(MessageStatus.Succeeded)]
  [InlineData(MessageStatus.Failed)]
  [InlineData(MessageStatus.Cancelled)]
  public async Task Given_NonPendingMessage_When_ProcessAsync_Then_NoSave(MessageStatus status)
  {
    Message message = CreateMessage(CreateEmailSender());
    switch (status)
    {
      case MessageStatus.Processing:
        message.Process();
        break;
      case MessageStatus.Succeeded:
        message.Process();
        message.Succeed();
        break;
      case MessageStatus.Failed:
        message.Process();
        message.Fail();
        break;
      case MessageStatus.Cancelled:
        message.Cancel();
        break;
    }
    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(status, message.Status);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message when the sender is missing.")]
  public async Task Given_MissingSender_When_ProcessAsync_Then_Failed()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync((Sender?)null);
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    _client.Verify(x => x.SendAsync(It.IsAny<Message>(), It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message when the sender is deleted.")]
  public async Task Given_DeletedSender_When_ProcessAsync_Then_Failed()
  {
    Sender sender = CreateEmailSender();
    sender.Delete();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    _client.Verify(x => x.SendAsync(It.IsAny<Message>(), It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message and keep provider data when sending fails.")]
  public async Task Given_MessageSendingException_When_ProcessAsync_Then_FailedWithProviderData()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    Dictionary<string, string> providerData = new() { ["code"] = "550" };

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new MessageSendingException(providerData));
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal("550", message.ResultData["code"]);
  }

  [Fact(DisplayName = "ProcessAsync: it should mark the current activity as failed when sending fails.")]
  public async Task Given_MessageSendingException_When_ProcessAsync_Then_CurrentActivityFailed()
  {
    using ActivityCollector collector = new();
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new MessageSendingException());
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    using (KrakenarActivity.Start("SendMessagesJob"))
    {
      await _processor.ProcessAsync(message.Id, _cancellationToken);
    }

    Activity recorded = collector.Single("SendMessagesJob");
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(ActivityStatusCode.Error, recorded.Status);
    Assert.Equal("An error occurred while sending the message.", recorded.StatusDescription);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message with empty result data when sending fails without provider data.")]
  public async Task Given_MessageSendingExceptionWithoutData_When_ProcessAsync_Then_Failed()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new MessageSendingException());
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Empty(message.ResultData);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message when the provider times out.")]
  public async Task Given_TimeoutException_When_ProcessAsync_Then_Failed()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new TimeoutException("The HTTP request timed out after 00:00:01."));
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Empty(message.ResultData);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message when the client throws an unexpected exception.")]
  public async Task Given_UnexpectedException_When_ProcessAsync_Then_Failed()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new InvalidOperationException("smtp down"));
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Empty(message.ResultData);
  }

  [Fact(DisplayName = "ProcessAsync: it should mark the current activity as failed when an unexpected exception occurs.")]
  public async Task Given_UnexpectedException_When_ProcessAsync_Then_CurrentActivityFailed()
  {
    using ActivityCollector collector = new();
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, _cancellationToken)).ThrowsAsync(new InvalidOperationException("smtp down"));
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    using (KrakenarActivity.Start("SendMessagesJob"))
    {
      await _processor.ProcessAsync(message.Id, _cancellationToken);
    }

    Activity recorded = collector.Single("SendMessagesJob");
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal(ActivityStatusCode.Error, recorded.Status);
    Assert.Equal("smtp down", recorded.StatusDescription);
  }

  [Fact(DisplayName = "ProcessAsync: it should fail the message when the provider client is missing.")]
  public async Task Given_MissingProviderClient_When_ProcessAsync_Then_Failed()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SmtpProviderSettings("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass"));
    Message message = CreateMessage(sender);

    _messageRepository.Setup(x => x.LoadAsync(message.Id, _cancellationToken)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, _cancellationToken)).ReturnsAsync(sender);
    _messageRepository.Setup(x => x.SaveAsync(message, _cancellationToken)).Returns(Task.CompletedTask);

    await _processor.ProcessAsync(message.Id, _cancellationToken);

    Assert.Equal(MessageStatus.Failed, message.Status);
  }

  [Fact(DisplayName = "ProcessAsync: it should rethrow when processing is cancelled.")]
  public async Task Given_CancelledToken_When_ProcessAsync_Then_OperationCanceledException()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    using CancellationTokenSource cts = new();
    cts.Cancel();

    _messageRepository.Setup(x => x.LoadAsync(message.Id, cts.Token)).ReturnsAsync(message);
    _senderRepository.Setup(x => x.LoadAsync(sender.Id, cts.Token)).ReturnsAsync(sender);
    _client.Setup(x => x.SendAsync(message, sender, cts.Token)).ThrowsAsync(new OperationCanceledException(cts.Token));
    _messageRepository.Setup(x => x.SaveAsync(message, cts.Token)).Returns(Task.CompletedTask);

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _processor.ProcessAsync(message.Id, cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
    Assert.Equal(MessageStatus.Processing, message.Status);
    _messageRepository.Verify(x => x.SaveAsync(message, cts.Token), Times.Once);
  }

  private Message CreateMessage(Sender sender, bool isDryRun = false)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    Recipient recipient = new(RecipientType.To, new Email("ada@example.com"));
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      [recipient],
      template,
      _locale,
      TemplateContent.PlainText("Hello Ada"),
      isDryRun: isDryRun);
  }

  private static Sender CreateEmailSender()
    => new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
}

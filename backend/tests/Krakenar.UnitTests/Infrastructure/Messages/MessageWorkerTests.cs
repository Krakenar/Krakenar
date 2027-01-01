using Krakenar.Core;
using Krakenar.Core.Messages;
using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class MessageWorkerTests : IDisposable
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<IMessageQuerier> _messageQuerier = new();
  private readonly Mock<IMessageProcessor> _messageProcessor = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageWorker _worker;

  public MessageWorkerTests()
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
    services.AddSingleton(_messageQuerier.Object);
    services.AddKrakenarInfrastructure();
    services.AddScoped<IMessageProcessor>(_ => _messageProcessor.Object);
    _serviceProvider = services.BuildServiceProvider();
    _worker = _serviceProvider.GetRequiredService<IMessageWorker>();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "ProcessAsync: it should process each due pending message.")]
  public async Task Given_DueMessages_When_ProcessAsync_Then_EachProcessed()
  {
    MessageId first = MessageId.NewId(realmId: null);
    MessageId second = MessageId.NewId(realmId: null);
    _messageQuerier.Setup(x => x.FindDuePendingIdsAsync(10, _cancellationToken)).ReturnsAsync([first, second]);
    _messageProcessor.Setup(x => x.ProcessAsync(It.IsAny<MessageId>(), _cancellationToken)).Returns(Task.CompletedTask);

    await _worker.ProcessAsync(_cancellationToken);

    _messageQuerier.Verify(x => x.FindDuePendingIdsAsync(10, _cancellationToken), Times.Once);
    _messageProcessor.Verify(x => x.ProcessAsync(first, _cancellationToken), Times.Once);
    _messageProcessor.Verify(x => x.ProcessAsync(second, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "ProcessAsync: it should do nothing when no message is due.")]
  public async Task Given_NoDueMessage_When_ProcessAsync_Then_ProcessorNotCalled()
  {
    _messageQuerier.Setup(x => x.FindDuePendingIdsAsync(10, _cancellationToken)).ReturnsAsync([]);

    await _worker.ProcessAsync(_cancellationToken);

    _messageProcessor.Verify(x => x.ProcessAsync(It.IsAny<MessageId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should stop when cancellation is requested between messages.")]
  public async Task Given_CancelledToken_When_ProcessAsync_Then_OperationCanceledException()
  {
    MessageId first = MessageId.NewId(realmId: null);
    MessageId second = MessageId.NewId(realmId: null);
    using CancellationTokenSource cts = new();
    _messageQuerier.Setup(x => x.FindDuePendingIdsAsync(10, cts.Token)).ReturnsAsync([first, second]);
    _messageProcessor.Setup(x => x.ProcessAsync(first, cts.Token))
      .Callback(() => cts.Cancel())
      .Returns(Task.CompletedTask);

    await Assert.ThrowsAsync<OperationCanceledException>(() => _worker.ProcessAsync(cts.Token));

    _messageProcessor.Verify(x => x.ProcessAsync(first, cts.Token), Times.Once);
    _messageProcessor.Verify(x => x.ProcessAsync(second, It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ProcessAsync: it should continue remaining messages when a processor throws.")]
  public async Task Given_ProcessorFailure_When_ProcessAsync_Then_RemainingProcessed()
  {
    MessageId first = MessageId.NewId(realmId: null);
    MessageId second = MessageId.NewId(realmId: null);
    _messageQuerier.Setup(x => x.FindDuePendingIdsAsync(10, _cancellationToken)).ReturnsAsync([first, second]);
    _messageProcessor.Setup(x => x.ProcessAsync(first, _cancellationToken)).ThrowsAsync(new InvalidOperationException("processor failed"));
    _messageProcessor.Setup(x => x.ProcessAsync(second, _cancellationToken)).Returns(Task.CompletedTask);

    await _worker.ProcessAsync(_cancellationToken);

    _messageProcessor.Verify(x => x.ProcessAsync(first, _cancellationToken), Times.Once);
    _messageProcessor.Verify(x => x.ProcessAsync(second, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "ProcessAsync: it should mark the current activity as failed when a processor throws.")]
  public async Task Given_ProcessorFailure_When_ProcessAsync_Then_CurrentActivityFailed()
  {
    using ActivityCollector collector = new();
    MessageId first = MessageId.NewId(realmId: null);
    MessageId second = MessageId.NewId(realmId: null);
    _messageQuerier.Setup(x => x.FindDuePendingIdsAsync(10, _cancellationToken)).ReturnsAsync([first, second]);
    _messageProcessor.Setup(x => x.ProcessAsync(first, _cancellationToken)).ThrowsAsync(new InvalidOperationException("processor failed"));
    _messageProcessor.Setup(x => x.ProcessAsync(second, _cancellationToken)).Returns(Task.CompletedTask);

    using (KrakenarActivity.Start("SendMessagesJob"))
    {
      await _worker.ProcessAsync(_cancellationToken);
    }

    Activity recorded = collector.Single("SendMessagesJob");
    Assert.Equal(ActivityStatusCode.Error, recorded.Status);
    Assert.Equal("processor failed", recorded.StatusDescription);
    _messageProcessor.Verify(x => x.ProcessAsync(second, _cancellationToken), Times.Once);
  }
}

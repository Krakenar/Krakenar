using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Quartz;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class SendMessagesJobTests
{
  private static readonly Type JobType = typeof(IMessageWorker).Assembly
    .GetType("Krakenar.Infrastructure.Messages.SendMessagesJob")
    ?? throw new InvalidOperationException("SendMessagesJob was not found.");

  private readonly Mock<IMessageWorker> _worker = new();
  private readonly Mock<IJobExecutionContext> _context = new();

  [Fact(DisplayName = "Execute: it should process due messages.")]
  public async Task Given_Worker_When_Execute_Then_MessagesProcessed()
  {
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

    await CreateJob().Execute(_context.Object, CancellationToken.None);

    _worker.Verify(x => x.ProcessAsync(It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact(DisplayName = "Execute: it should forward the cancellation token to ProcessAsync.")]
  public async Task Given_CancellationToken_When_Execute_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    CancellationToken observed = default;
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>()))
      .Callback<CancellationToken>(token => observed = token)
      .Returns(Task.CompletedTask);

    await CreateJob().Execute(_context.Object, cts.Token);

    Assert.Equal(cts.Token, observed);
  }

  [Fact(DisplayName = "Execute: it should emit a job span.")]
  public async Task Given_Worker_When_Execute_Then_JobSpanEmitted()
  {
    using ActivityCollector collector = new();
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

    await CreateJob().Execute(_context.Object, CancellationToken.None);

    Activity activity = collector.Single("SendMessagesJob");
    Assert.Equal("SendMessagesJob", activity.GetTagItem("krakenar.job.name"));
    Assert.Equal(ActivityStatusCode.Unset, activity.Status);
  }

  [Fact(DisplayName = "Execute: it should propagate a process failure.")]
  public async Task Given_ProcessFailure_When_Execute_Then_ExceptionThrown()
  {
    InvalidOperationException exception = new("process failed");
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>())).ThrowsAsync(exception);

    InvalidOperationException thrown = await Assert.ThrowsAsync<InvalidOperationException>(
      async () => await CreateJob().Execute(_context.Object, CancellationToken.None));

    Assert.Same(exception, thrown);
  }

  [Fact(DisplayName = "Execute: it should mark the job span as failed when process fails.")]
  public async Task Given_ProcessFailure_When_Execute_Then_JobSpanFailed()
  {
    using ActivityCollector collector = new();
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("process failed"));

    await Assert.ThrowsAsync<InvalidOperationException>(
      async () => await CreateJob().Execute(_context.Object, CancellationToken.None));

    Activity activity = collector.Single("SendMessagesJob");
    Assert.Equal(ActivityStatusCode.Error, activity.Status);
    Assert.Equal("process failed", activity.StatusDescription);
  }

  [Fact(DisplayName = "Execute: it should propagate cancellation from ProcessAsync.")]
  public async Task Given_CancelledProcess_When_Execute_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    _worker.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>()))
      .Returns<CancellationToken>(token => Task.FromCanceled(token));

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      async () => await CreateJob().Execute(_context.Object, cts.Token));
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should schedule the send-messages job every five seconds.")]
  public async Task Given_Infrastructure_When_SchedulerResolved_Then_SendMessagesJobScheduled()
  {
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
    services.AddKrakenarInfrastructure();
    await using ServiceProvider provider = services.BuildServiceProvider();

    IScheduler scheduler = await provider.GetRequiredService<ISchedulerFactory>().GetScheduler();
    JobKey jobKey = new(JobType.Name);
    IJobDetail? job = await scheduler.GetJobDetail(jobKey);
    ISimpleTrigger trigger = Assert.IsAssignableFrom<ISimpleTrigger>(Assert.Single(await scheduler.GetTriggersOfJob(jobKey)));

    Assert.NotNull(job);
    Assert.Equal(JobType, job.JobType);
    Assert.True(job.ConcurrentExecutionDisallowed);
    Assert.Equal(JobType.Name, trigger.Key.Name);
    Assert.Equal(TimeSpan.FromSeconds(5), trigger.RepeatInterval);
    Assert.Equal(-1, trigger.RepeatCount);
  }

  private IJob CreateJob()
  {
    ConstructorInfo constructor = JobType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single();
    return (IJob)constructor.Invoke([_worker.Object]);
  }
}

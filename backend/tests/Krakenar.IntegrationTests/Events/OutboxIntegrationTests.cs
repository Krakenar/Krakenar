using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core;
using Krakenar.Core.Roles;
using Krakenar.Core.Roles.Events;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Infrastructure;
using Krakenar.Infrastructure.Events;
using Logitar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Events;

[Trait(Traits.Category, Categories.Integration)]
public class OutboxIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IEventStore _eventStore;
  private readonly IOutboxWorker _outboxWorker;
  private readonly IRoleService _roleService;
  private readonly OutboxHandlerControl _handlerControl;

  public OutboxIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _eventStore = ServiceProvider.GetRequiredService<IEventStore>();
    _outboxWorker = ServiceProvider.GetRequiredService<IOutboxWorker>();
    _roleService = ServiceProvider.GetRequiredService<IRoleService>();
    _handlerControl = ServiceProvider.GetRequiredService<OutboxHandlerControl>();
  }

  protected override IServiceProvider BuildServiceProvider()
  {
    string? connectionString = EnvironmentHelper.TryGetString("POSTGRESQLCONNSTR_Krakenar")
      ?? Configuration.GetConnectionString("PostgreSQL")
      ?? throw new InvalidOperationException("The PostgreSQL connection string was not found.");

    ServiceCollection services = new();
    services.AddSingleton(Configuration);
    services.AddLogging();
    services.AddKrakenarCore();
    services.AddKrakenarInfrastructure();
    services.AddKrakenarEntityFrameworkCore();
    services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Replace("{Database}", GetType().Name), DatabaseSettings.Initialize(Configuration));
    services.AddSingleton<IApplicationContext>(Context);
    services.AddSingleton<OutboxHandlerControl>();
    services.AddScoped<IEventHandler<RoleCreated>, ControllableRoleCreatedHandler>();
    return services.BuildServiceProvider();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();
    await _outboxWorker.PublishAsync();
    _handlerControl.Reset();
  }

  [Fact(DisplayName = "It should append events and unpublished outbox rows when a role is created.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_EventsAndOutboxAppended()
  {
    RoleDto role = await CreateRoleAsync("editor", "Editor");
    StreamId streamId = StreamIdOf(role);

    IReadOnlyCollection<DomainEvent> stream = await _eventStore.FetchAsync(streamId);
    Assert.Equal(2, stream.Count);
    RoleCreated created = Assert.IsType<RoleCreated>(stream.First());
    Assert.Equal("editor", created.UniqueName.Value);
    Assert.Equal(1, created.Version);
    RoleUpdated updated = Assert.IsType<RoleUpdated>(stream.Last());
    Assert.Equal(2, updated.Version);

    EventEntity[] events = await LoadEventsAsync(streamId);
    Assert.Equal(2, events.Length);
    Assert.Equal(typeof(RoleCreated).GetNamespaceQualifiedName(), events[0].Type);
    Assert.Equal(typeof(RoleUpdated).GetNamespaceQualifiedName(), events[1].Type);

    OutboxEntity[] outbox = await LoadOutboxAsync(streamId);
    Assert.Equal(2, outbox.Length);
    Assert.All(outbox, row =>
    {
      Assert.Null(row.PublishedOn);
      Assert.Equal(0, row.Attempts);
      Assert.NotNull(row.NextAttemptOn);
      Assert.Null(row.ExpiresOn);
      Assert.Null(row.Error);
      Assert.Null(row.TraceParent);
      Assert.Null(row.TraceState);
    });
  }

  [Fact(DisplayName = "It should return an empty stream when the identifier is unknown.")]
  public async Task Given_UnknownStream_When_Fetch_Then_Empty()
  {
    IReadOnlyCollection<DomainEvent> stream = await _eventStore.FetchAsync(StreamId.NewId());

    Assert.Empty(stream);
  }

  [Fact(DisplayName = "It should fetch several streams and omit unknown identifiers.")]
  public async Task Given_TwoRoles_When_FetchMany_Then_BothStreamsReturned()
  {
    RoleDto editor = await CreateRoleAsync("editor");
    RoleDto manager = await CreateRoleAsync("manager");
    StreamId missing = StreamId.NewId();

    IReadOnlyDictionary<StreamId, IReadOnlyCollection<DomainEvent>> streams = await _eventStore.FetchAsync(
      [StreamIdOf(editor), StreamIdOf(manager), missing]);

    Assert.Equal(2, streams.Count);
    Assert.IsType<RoleCreated>(Assert.Single(streams[StreamIdOf(editor)]));
    Assert.IsType<RoleCreated>(Assert.Single(streams[StreamIdOf(manager)]));
    Assert.False(streams.ContainsKey(missing));
  }

  [Fact(DisplayName = "It should keep deleted role events in the stream.")]
  public async Task Given_Role_When_Delete_Then_StreamKept()
  {
    RoleDto role = await CreateRoleAsync("editor");

    RoleDto deleted = await _roleService.DeleteAsync(role.Id);
    Assert.Equal(role.Id, deleted.Id);

    IReadOnlyCollection<DomainEvent> stream = await _eventStore.FetchAsync(StreamIdOf(role));
    Assert.Equal(2, stream.Count);
    Assert.IsType<RoleDeleted>(stream.Last());
    Assert.Equal(2, (await LoadOutboxAsync(StreamIdOf(role))).Length);
  }

  [Fact(DisplayName = "It should publish due outbox events and mark them published.")]
  public async Task Given_DueOutbox_When_Publish_Then_Published()
  {
    RoleDto role = await CreateRoleAsync("editor", "Editor");

    await _outboxWorker.PublishAsync();

    OutboxEntity[] outbox = await LoadOutboxAsync(StreamIdOf(role));
    Assert.Equal(2, outbox.Length);
    Assert.All(outbox, row =>
    {
      Assert.NotNull(row.PublishedOn);
      Assert.Equal(DateTimeKind.Utc, row.PublishedOn?.Kind);
      Assert.Equal(1, row.Attempts);
      Assert.Null(row.NextAttemptOn);
      Assert.Null(row.Error);
    });
    RoleCreated received = Assert.Single(_handlerControl.Received);
    Assert.Equal("editor", received.UniqueName.Value);
  }

  [Fact(DisplayName = "It should skip outbox rows that are already published.")]
  public async Task Given_PublishedOutbox_When_Publish_Then_Unchanged()
  {
    RoleDto role = await CreateRoleAsync("editor");
    await _outboxWorker.PublishAsync();
    OutboxEntity published = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));

    await _outboxWorker.PublishAsync();

    OutboxEntity unchanged = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Equal(published.PublishedOn, unchanged.PublishedOn);
    Assert.Equal(1, unchanged.Attempts);
    Assert.Single(_handlerControl.Received);
  }

  [Fact(DisplayName = "It should skip outbox rows whose next attempt is in the future.")]
  public async Task Given_FutureNextAttempt_When_Publish_Then_Skipped()
  {
    RoleDto role = await CreateRoleAsync("editor");
    DateTime nextAttemptOn = DateTime.UtcNow.AddHours(1);
    await SetOutboxAsync(StreamIdOf(role), nextAttemptOn: nextAttemptOn);

    await _outboxWorker.PublishAsync();

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(0, outbox.Attempts);
    Assert.Empty(_handlerControl.Received);
  }

  [Fact(DisplayName = "It should skip expired outbox rows.")]
  public async Task Given_ExpiredOutbox_When_Publish_Then_Skipped()
  {
    RoleDto role = await CreateRoleAsync("editor");
    await SetOutboxAsync(StreamIdOf(role), expiresOn: DateTime.UtcNow.AddMinutes(-1));

    await _outboxWorker.PublishAsync();

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(0, outbox.Attempts);
    Assert.Empty(_handlerControl.Received);
  }

  [Fact(DisplayName = "It should record the handler error and stop retrying when retry is disabled.")]
  public async Task Given_HandlerFailure_When_Publish_Then_FailedWithoutRetry()
  {
    RoleDto role = await CreateRoleAsync("editor");
    _handlerControl.ShouldFail = true;
    _handlerControl.ErrorMessage = "handler failed";

    await _outboxWorker.PublishAsync();

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(1, outbox.Attempts);
    Assert.Null(outbox.NextAttemptOn);
    Assert.NotNull(outbox.Error);
    ErrorDto? error = JsonSerializer.Deserialize<ErrorDto>(outbox.Error);
    Assert.NotNull(error);
    Assert.Equal("InvalidOperation", error.Code);
    Assert.Equal("handler failed", error.Message);
    Assert.DoesNotContain("TargetInvocation", error.Code, StringComparison.Ordinal);
    Assert.DoesNotContain("target of an invocation", error.Message, StringComparison.OrdinalIgnoreCase);

    _handlerControl.ShouldFail = false;
    await _outboxWorker.PublishAsync();

    OutboxEntity unchanged = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Null(unchanged.PublishedOn);
    Assert.Equal(1, unchanged.Attempts);
  }

  [Fact(DisplayName = "It should persist the command trace context on outbox rows.")]
  public async Task Given_CurrentActivity_When_CreateOrReplace_Then_TraceContextPersisted()
  {
    List<Activity> activities = [];
    using ActivityListener listener = ListenToKrakenarActivities(activities);

    RoleDto role;
    using (Activity? parent = KrakenarActivity.Start("integration-test"))
    {
      Assert.NotNull(parent);
      parent.TraceStateString = "krakenar=outbox";
      role = await CreateRoleAsync("editor");
    }

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Activity command = SingleActivity(activities, item => item.Id == outbox.TraceParent);
    Assert.Equal("CreateOrReplaceRoleCommand", command.OperationName);
    Assert.Equal(command.TraceStateString, outbox.TraceState);
  }

  [Fact(DisplayName = "It should link the published domain event span to the stored command context.")]
  public async Task Given_StoredTraceContext_When_Publish_Then_DomainEventLinkedToCommand()
  {
    List<Activity> activities = [];
    using ActivityListener listener = ListenToKrakenarActivities(activities);

    RoleDto role = await CreateRoleAsync("editor");
    EventEntity persisted = Assert.Single(await LoadEventsAsync(StreamIdOf(role)));
    OutboxEntity stored = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Activity command = SingleActivity(activities, item => item.Id == stored.TraceParent);
    Assert.Equal("CreateOrReplaceRoleCommand", command.OperationName);

    using (KrakenarActivity.Start("PublishOutboxEventsJob"))
    {
      await _outboxWorker.PublishAsync();
    }

    Activity domainEvent = SingleDomainEvent(activities, persisted.Id);
    Activity job = SingleActivity(activities, item => item.OperationName == "PublishOutboxEventsJob" && item.SpanId == domainEvent.ParentSpanId);
    Assert.Equal(job.TraceId, domainEvent.TraceId);
    Assert.NotEqual(command.TraceId, domainEvent.TraceId);
    ActivityLink link = Assert.Single(domainEvent.Links);
    Assert.Equal(command.TraceId, link.Context.TraceId);
    Assert.Equal(command.SpanId, link.Context.SpanId);
  }

  [Fact(DisplayName = "It should publish an outbox event when the stored trace parent is invalid.")]
  public async Task Given_InvalidTraceParent_When_Publish_Then_PublishedWithoutLink()
  {
    List<Activity> activities = [];
    using ActivityListener listener = ListenToKrakenarActivities(activities);

    RoleDto role = await CreateRoleAsync("editor");
    EventEntity persisted = Assert.Single(await LoadEventsAsync(StreamIdOf(role)));
    await SetTraceParentAsync(StreamIdOf(role), "not-a-trace-parent");

    using (KrakenarActivity.Start("PublishOutboxEventsJob"))
    {
      await _outboxWorker.PublishAsync();
    }

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.NotNull(outbox.PublishedOn);
    Activity domainEvent = SingleDomainEvent(activities, persisted.Id);
    Assert.Empty(domainEvent.Links);
    Assert.Single(_handlerControl.Received);
  }

  [Fact(DisplayName = "It should mark the current activity as failed when a handler fails.")]
  public async Task Given_HandlerFailure_When_Publish_Then_CurrentActivityFailed()
  {
    List<Activity> activities = [];
    using ActivityListener listener = ListenToKrakenarActivities(activities);

    RoleDto role = await CreateRoleAsync("editor");
    _handlerControl.ShouldFail = true;
    _handlerControl.ErrorMessage = "handler failed";

    using (KrakenarActivity.Start("PublishOutboxEventsJob"))
    {
      await _outboxWorker.PublishAsync();
    }

    EventEntity persisted = Assert.Single(await LoadEventsAsync(StreamIdOf(role)));
    Activity domainEvent = SingleDomainEvent(activities, persisted.Id);
    Activity recorded = SingleActivity(activities, item => item.OperationName == "PublishOutboxEventsJob" && item.SpanId == domainEvent.ParentSpanId);
    Assert.Equal(ActivityStatusCode.Error, recorded.Status);
    Assert.Equal("handler failed", recorded.StatusDescription);
    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(StreamIdOf(role)));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(1, outbox.Attempts);
  }

  [Fact(DisplayName = "It should publish at most one hundred due outbox rows.")]
  public async Task Given_MoreThanBatchSize_When_Publish_Then_RemainderKept()
  {
    for (int i = 0; i < 51; i++)
    {
      await CreateRoleAsync($"role{i}", $"Role {i}");
    }
    Assert.Equal(102, await CountUnpublishedAsync());

    await _outboxWorker.PublishAsync();

    Assert.Equal(2, await CountUnpublishedAsync());
  }

  [Fact(DisplayName = "It should throw OperationCanceledException when publish is cancelled.")]
  public async Task Given_CancelledToken_When_Publish_Then_OperationCanceledException()
  {
    await CreateRoleAsync("editor");
    using CancellationTokenSource cts = new();
    cts.Cancel();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _outboxWorker.PublishAsync(cts.Token));
  }

  private async Task<RoleDto> CreateRoleAsync(string uniqueName, string? displayName = null)
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = uniqueName,
      DisplayName = displayName
    };
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, Guid.NewGuid());
    Assert.True(result.Created);
    return result.Role;
  }

  private StreamId StreamIdOf(RoleDto role) => new RoleId(Context.RealmId, role.Id).StreamId;

  private static ActivityListener ListenToKrakenarActivities(List<Activity> activities)
  {
    ActivityListener listener = new()
    {
      ShouldListenTo = static source => source.Name == KrakenarActivity.Name,
      Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity =>
      {
        lock (activities)
        {
          activities.Add(activity);
        }
      }
    };
    ActivitySource.AddActivityListener(listener);
    return listener;
  }

  private static Activity SingleDomainEvent(List<Activity> activities, Guid id)
    => SingleActivity(activities, item => item.OperationName == nameof(RoleCreated) && Equals(item.GetTagItem("krakenar.domain_event.id"), id));

  private static Activity SingleActivity(List<Activity> activities, Func<Activity, bool> predicate)
  {
    Activity[] snapshot;
    lock (activities)
    {
      snapshot = [.. activities];
    }
    return Assert.Single(snapshot, activity => predicate(activity));
  }

  private async Task<EventEntity[]> LoadEventsAsync(StreamId streamId)
  {
    return await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .OrderBy(x => x.Version)
      .ToArrayAsync();
  }

  private async Task<OutboxEntity[]> LoadOutboxAsync(StreamId streamId)
  {
    long[] eventIds = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .Select(x => x.EventId)
      .ToArrayAsync();
    return await _database.Outbox.AsNoTracking()
      .Where(x => eventIds.Contains(x.EventId))
      .OrderBy(x => x.EventId)
      .ToArrayAsync();
  }

  private async Task SetOutboxAsync(StreamId streamId, DateTime? nextAttemptOn = null, DateTime? expiresOn = null)
  {
    long[] eventIds = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .Select(x => x.EventId)
      .ToArrayAsync();
    if (nextAttemptOn.HasValue)
    {
      await _database.Outbox.Where(x => eventIds.Contains(x.EventId))
        .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.NextAttemptOn, nextAttemptOn.Value.AsUniversalTime()));
    }
    if (expiresOn.HasValue)
    {
      await _database.Outbox.Where(x => eventIds.Contains(x.EventId))
        .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ExpiresOn, expiresOn.Value.AsUniversalTime()));
    }
  }

  private async Task SetTraceParentAsync(StreamId streamId, string traceParent)
  {
    long[] eventIds = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .Select(x => x.EventId)
      .ToArrayAsync();
    await _database.Outbox.Where(x => eventIds.Contains(x.EventId))
      .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.TraceParent, traceParent));
  }

  private Task<int> CountUnpublishedAsync()
    => _database.Outbox.AsNoTracking().CountAsync(x => !x.PublishedOn.HasValue);
}

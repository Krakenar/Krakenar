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
public class OutboxMaximumDelayIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IOutboxWorker _outboxWorker;
  private readonly IRoleService _roleService;
  private readonly OutboxHandlerControl _handlerControl;

  public OutboxMaximumDelayIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _outboxWorker = ServiceProvider.GetRequiredService<IOutboxWorker>();
    _roleService = ServiceProvider.GetRequiredService<IRoleService>();
    _handlerControl = ServiceProvider.GetRequiredService<OutboxHandlerControl>();
  }

  protected override IConfiguration BuildConfiguration() => new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
      ["Outbox:Retry:Algorithm"] = "Linear",
      ["Outbox:Retry:Delay"] = "30000",
      ["Outbox:Retry:MaximumAttempts"] = "4",
      ["Outbox:Retry:MaximumDelay"] = "45000"
    })
    .Build();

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

  [Fact(DisplayName = "It should schedule the first linear retry without exceeding the maximum delay.")]
  public async Task Given_FirstLinearFailure_When_Publish_Then_DelayEqualsAttemptTimesDelay()
  {
    RoleDto role = await CreateRoleAsync("editor");
    _handlerControl.ShouldFail = true;
    DateTime before = DateTime.Now.AsUniversalTime();

    await _outboxWorker.PublishAsync();

    DateTime after = DateTime.Now.AsUniversalTime();
    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(role));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(1, outbox.Attempts);
    DateTime nextAttemptOn = Assert.NotNull(outbox.NextAttemptOn);
    Assert.InRange(nextAttemptOn, before.AddSeconds(29), after.AddSeconds(31));
  }

  [Fact(DisplayName = "It should cap a later linear retry delay by the configured maximum delay.")]
  public async Task Given_LinearDelayAboveMaximum_When_Publish_Then_DelayCapped()
  {
    RoleDto role = await CreateRoleAsync("editor");
    _handlerControl.ShouldFail = true;
    await _outboxWorker.PublishAsync();
    await SetNextAttemptOnAsync(role, DateTime.UtcNow.AddMinutes(-1));
    DateTime before = DateTime.Now.AsUniversalTime();

    await _outboxWorker.PublishAsync();

    DateTime after = DateTime.Now.AsUniversalTime();
    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(role));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(2, outbox.Attempts);
    DateTime nextAttemptOn = Assert.NotNull(outbox.NextAttemptOn);
    Assert.InRange(nextAttemptOn, before.AddSeconds(44), after.AddSeconds(46));
  }

  private async Task<RoleDto> CreateRoleAsync(string uniqueName)
  {
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(new CreateOrReplaceRolePayload
    {
      UniqueName = uniqueName
    }, Guid.NewGuid());
    Assert.True(result.Created);
    return result.Role;
  }

  private async Task<OutboxEntity[]> LoadOutboxAsync(RoleDto role)
  {
    string streamId = new RoleId(Context.RealmId, role.Id).Value;
    long[] eventIds = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId)
      .Select(x => x.EventId)
      .ToArrayAsync();
    return await _database.Outbox.AsNoTracking()
      .Where(x => eventIds.Contains(x.EventId))
      .OrderBy(x => x.EventId)
      .ToArrayAsync();
  }

  private async Task SetNextAttemptOnAsync(RoleDto role, DateTime nextAttemptOn)
  {
    string streamId = new RoleId(Context.RealmId, role.Id).Value;
    long[] eventIds = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId)
      .Select(x => x.EventId)
      .ToArrayAsync();
    await _database.Outbox.Where(x => eventIds.Contains(x.EventId))
      .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.NextAttemptOn, nextAttemptOn.AsUniversalTime()));
  }
}

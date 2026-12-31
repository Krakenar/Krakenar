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
public class OutboxRetryExpiryIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IOutboxWorker _outboxWorker;
  private readonly IRoleService _roleService;
  private readonly OutboxHandlerControl _handlerControl;

  public OutboxRetryExpiryIntegrationTests()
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
      ["Outbox:TimeToLive"] = "00:00:05",
      ["Outbox:Retry:Algorithm"] = "Fixed",
      ["Outbox:Retry:Delay"] = "60000",
      ["Outbox:Retry:MaximumAttempts"] = "3",
      ["Outbox:Retry:MaximumDelay"] = "60000"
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

  [Fact(DisplayName = "It should stop retrying when the next attempt would occur after expiration.")]
  public async Task Given_NextAttemptAfterExpiration_When_Publish_Then_RetryStopped()
  {
    RoleDto role = await CreateRoleAsync("editor");
    _handlerControl.ShouldFail = true;
    _handlerControl.ErrorMessage = "handler failed";

    await _outboxWorker.PublishAsync();

    OutboxEntity outbox = Assert.Single(await LoadOutboxAsync(role));
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(1, outbox.Attempts);
    Assert.Null(outbox.NextAttemptOn);
    Assert.NotNull(outbox.ExpiresOn);
    Assert.Contains("handler failed", outbox.Error);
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
}

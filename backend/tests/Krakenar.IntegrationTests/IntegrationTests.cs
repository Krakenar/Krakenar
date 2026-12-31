using Bogus;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Platform.Commands;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Infrastructure;
using Logitar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar;

public abstract class IntegrationTests : IAsyncLifetime
{
  private const string Username = "admin";

  protected virtual Faker Faker { get; } = new();
  protected virtual TestContext Context { get; } = new();

  protected IConfiguration Configuration { get; }
  protected IServiceProvider ServiceProvider { get; }

  protected IntegrationTests()
  {
    Configuration = BuildConfiguration();
    ServiceProvider = BuildServiceProvider();
    Context.EncryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
  }

  protected virtual IConfiguration BuildConfiguration() => new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

  protected virtual IServiceProvider BuildServiceProvider()
  {
    string? connectionString = EnvironmentHelper.TryGetString("POSTGRESQLCONNSTR_Krakenar")
      ?? Configuration.GetConnectionString("PostgreSQL")
      ?? throw new InvalidOperationException("The PostgreSQL connection string was not found.");

    ServiceCollection services = new();
    services.AddSingleton(Configuration);

    services.AddKrakenarCore();
    services.AddKrakenarInfrastructure();
    services.AddKrakenarEntityFrameworkCore();
    services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Replace("{Database}", GetType().Name), TimeoutSettings.Initialize(Configuration));
    services.AddSingleton<IApplicationContext>(Context);

    return services.BuildServiceProvider();
  }

  public virtual async Task InitializeAsync()
  {
    await MigrateDatabaseAsync();
    await ResetDatabaseAsync();
    await InitializePlatformAsync();
    await SetUpContextAsync();
  }
  protected virtual async Task MigrateDatabaseAsync()
  {
    CommandBus commandBus = new(ServiceProvider);
    MigrateDatabaseCommand command = new(Migrate: true);
    await commandBus.ExecuteAsync(command, cancellationToken: default);
  }
  protected virtual async Task ResetDatabaseAsync()
  {
    KrakenarContext krakenar = ServiceProvider.GetRequiredService<KrakenarContext>();
    await krakenar.Database.ExecuteSqlRawAsync("""
  DO $$
  DECLARE
    tables text;
  BEGIN
    SELECT string_agg(format('%I.%I', schemaname, tablename), ', ')
    INTO tables
    FROM pg_tables
    WHERE schemaname NOT IN ('pg_catalog', 'information_schema')
      AND schemaname NOT LIKE 'pg_toast%'
      AND tablename <> '__EFMigrationsHistory';
    IF tables IS NOT NULL THEN
      EXECUTE 'TRUNCATE TABLE ' || tables || ' RESTART IDENTITY CASCADE';
    END IF;
  END $$;
  """);
  }
  protected virtual async Task InitializePlatformAsync()
  {
    CommandBus commandBus = new(ServiceProvider);
    InitializePlatformCommand command = new("en", Username, "P@s$W0rD");
    await commandBus.ExecuteAsync(command, cancellationToken: default);
  }
  protected virtual async Task SetUpContextAsync()
  {
    IEncryptionManager encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    IRealmQuerier realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    IRealmRepository realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    ITokenManager tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    IUserQuerier userQuerier = ServiceProvider.GetRequiredService<IUserQuerier>();

    UserDto? user = await userQuerier.ReadAsync(Username);
    Assert.NotNull(user);
    Context.Party = new ActingParty(new ActorId(ActorType.User, user.Id), Subject: null);

    Realm realm = new(
      RealmId.NewId(),
      new Slug("kraken"),
      new SigningKey(encryptionManager.Encrypt(tokenManager.GenerateSecret())),
      new UniqueNameSettings(),
      new PasswordSettings(),
      requireUniqueEmail: true,
      requireConfirmedAccount: true,
      Context.Timestamp,
      Context.Party);
    await realmRepository.SaveAsync(realm);
    Context.Realm = realm;

    ResolvedRealm? resolvedRealm = await realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolvedRealm);
    Context.RealmRowId = resolvedRealm.RowId;
  }

  public Task DisposeAsync() => Task.CompletedTask;
}

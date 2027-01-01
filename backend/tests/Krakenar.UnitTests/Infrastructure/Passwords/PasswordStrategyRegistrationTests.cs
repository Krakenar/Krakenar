using Krakenar.Core;
using Krakenar.Core.Passwords;
using Krakenar.Core.Settings;
using Krakenar.Infrastructure.Passwords.Argon2id;
using Krakenar.Infrastructure.Passwords.Pbkdf2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordStrategyRegistrationTests : IDisposable
{
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly ServiceProvider _serviceProvider;

  public PasswordStrategyRegistrationTests()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings());

    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Http:TimeoutSeconds"] = "15",
        ["Smtp:TimeoutSeconds"] = "30",
        ["Passwords:Pbkdf2:Iterations"] = "10000",
        ["Passwords:Pbkdf2:SaltLength"] = "16",
        ["Passwords:Pbkdf2:HashLength"] = "32",
        ["Passwords:Argon2id:MemorySize"] = "32",
        ["Passwords:Argon2id:Iterations"] = "1",
        ["Passwords:Argon2id:DegreeOfParallelism"] = "1",
        ["Passwords:Argon2id:SaltLength"] = "16",
        ["Passwords:Argon2id:HashLength"] = "16"
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddSingleton(_applicationContext.Object);
    services.AddKrakenarInfrastructure();
    _serviceProvider = services.BuildServiceProvider();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register the PBKDF2 strategy as a keyed singleton.")]
  public void Given_Infrastructure_When_ResolvingPbkdf2_Then_KeyedSingletonReturned()
  {
    IPasswordStrategy first = _serviceProvider.GetRequiredKeyedService<IPasswordStrategy>(Pbkdf2Password.Key);
    IPasswordStrategy second = _serviceProvider.GetRequiredKeyedService<IPasswordStrategy>(Pbkdf2Password.Key);

    Assert.IsType<Pbkdf2Strategy>(first);
    Assert.Same(first, second);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register the Argon2id strategy as a keyed singleton.")]
  public void Given_Infrastructure_When_ResolvingArgon2id_Then_KeyedSingletonReturned()
  {
    IPasswordStrategy first = _serviceProvider.GetRequiredKeyedService<IPasswordStrategy>(Argon2idPassword.Key);
    IPasswordStrategy second = _serviceProvider.GetRequiredKeyedService<IPasswordStrategy>(Argon2idPassword.Key);

    Assert.IsType<Argon2idStrategy>(first);
    Assert.Same(first, second);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should leave IPasswordStrategy unregistered without a key.")]
  public void Given_Infrastructure_When_ResolvingUnkeyedStrategy_Then_NullReturned()
  {
    Assert.Null(_serviceProvider.GetService<IPasswordStrategy>());
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should return null for an unknown password strategy key.")]
  public void Given_UnknownKey_When_ResolvingKeyedStrategy_Then_NullReturned()
  {
    Assert.Null(_serviceProvider.GetKeyedService<IPasswordStrategy>("Unknown"));
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register PasswordManager as a singleton.")]
  public void Given_Infrastructure_When_ResolvingPasswordManager_Then_SingletonReturned()
  {
    IPasswordManager first = _serviceProvider.GetRequiredService<IPasswordManager>();
    IPasswordManager second = _serviceProvider.GetRequiredService<IPasswordManager>();

    Assert.IsType<PasswordManager>(first);
    Assert.Same(first, second);
  }

  [Fact(DisplayName = "PasswordManager: it should hash with the keyed PBKDF2 strategy from configuration.")]
  public void Given_Pbkdf2Strategy_When_Hash_Then_Pbkdf2PrefixUsed()
  {
    IPasswordManager manager = _serviceProvider.GetRequiredService<IPasswordManager>();

    Password hashed = manager.Hash("strategy-secret");

    Assert.StartsWith($"{Pbkdf2Password.Key}{Password.Separator}", hashed.Encode());
    Assert.True(manager.Verify("strategy-secret", hashed.Encode()));
    Assert.False(manager.Verify("wrong", hashed.Encode()));
  }

  [Fact(DisplayName = "PasswordManager: it should hash with the keyed Argon2id strategy from configuration.")]
  public void Given_Argon2idStrategy_When_Hash_Then_Argon2idPrefixUsed()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings(8, 8, true, true, true, true, Argon2idPassword.Key));
    IPasswordManager manager = _serviceProvider.GetRequiredService<IPasswordManager>();

    Password hashed = manager.Hash("strategy-secret");

    Assert.StartsWith($"{Argon2idPassword.Key}{Password.Separator}", hashed.Encode());
    Assert.True(manager.Verify("strategy-secret", hashed.Encode()));
    Assert.False(manager.Verify("wrong", hashed.Encode()));
  }

  [Fact(DisplayName = "PasswordManager: it should verify a PBKDF2 hash after the hashing strategy changes to Argon2id.")]
  public void Given_Pbkdf2Hash_When_StrategyChanged_Then_PrefixStillVerified()
  {
    IPasswordManager manager = _serviceProvider.GetRequiredService<IPasswordManager>();
    Password hashed = manager.Hash("strategy-secret");
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings(8, 8, true, true, true, true, Argon2idPassword.Key));

    Assert.True(manager.Verify("strategy-secret", hashed.Encode()));
  }
}

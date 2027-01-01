using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageClientRegistrationTests : IDisposable
{
  private readonly ServiceProvider _serviceProvider;

  public MessageClientRegistrationTests()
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
    _serviceProvider = services.BuildServiceProvider();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register IHttpClientFactory.")]
  public void Given_Infrastructure_When_ResolvingFactory_Then_FactoryRegistered()
  {
    Assert.NotNull(_serviceProvider.GetService<IHttpClientFactory>());
  }

  [Theory(DisplayName = "AddKrakenarInfrastructure: it should register HTTP message clients as keyed transient typed clients.")]
  [InlineData(SenderProvider.SendGrid, "SendGridClient")]
  [InlineData(SenderProvider.Mailgun, "MailgunClient")]
  [InlineData(SenderProvider.Twilio, "TwilioClient")]
  public void Given_HttpProvider_When_ResolvingTwice_Then_TransientTypedClientReturned(SenderProvider provider, string clientName)
  {
    IMessageClient first = _serviceProvider.GetRequiredKeyedService<IMessageClient>(provider);
    IMessageClient second = _serviceProvider.GetRequiredKeyedService<IMessageClient>(provider);

    Assert.Equal(clientName, first.GetType().Name);
    Assert.Equal(clientName, second.GetType().Name);
    Assert.NotSame(first, second);
  }

  [Theory(DisplayName = "AddKrakenarInfrastructure: it should configure typed HTTP message clients with the finite HTTP timeout.")]
  [InlineData("SendGridClient")]
  [InlineData("MailgunClient")]
  [InlineData("TwilioClient")]
  public void Given_Infrastructure_When_CreatingTypedClient_Then_TimeoutConfigured(string clientName)
  {
    IHttpClientFactory factory = _serviceProvider.GetRequiredService<IHttpClientFactory>();
    using HttpClient client = factory.CreateClient(clientName);

    Assert.Equal(TimeSpan.FromSeconds(15), client.Timeout);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register the SMTP message client as a keyed singleton.")]
  public void Given_SmtpProvider_When_ResolvingTwice_Then_SameClientReturned()
  {
    IMessageClient first = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.SmtpProvider);
    IMessageClient second = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.SmtpProvider);

    Assert.Equal("SmtpProviderClient", first.GetType().Name);
    Assert.Same(first, second);
  }
}

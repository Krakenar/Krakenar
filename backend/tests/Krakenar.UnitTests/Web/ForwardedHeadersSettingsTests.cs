using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ForwardedHeadersSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the host forward limit and empty trusted lists.")]
  public void Given_HostConfiguration_When_Initialize_Then_Defaults()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ForwardedHeaders:ForwardLimit"] = "1"
      })
      .Build();

    ForwardedHeadersSettings settings = ForwardedHeadersSettings.Initialize(configuration);

    Assert.Equal(1, settings.ForwardLimit);
    Assert.Empty(settings.KnownProxies);
    Assert.Empty(settings.KnownNetworks);
  }

  [Fact(DisplayName = "Initialize: it should bind forwarded header values from configuration.")]
  public void Given_Configuration_When_Initialize_Then_ValuesBound()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ForwardedHeaders:ForwardLimit"] = "2",
        ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.10",
        ["ForwardedHeaders:KnownNetworks:0"] = "10.0.0.0/8"
      })
      .Build();

    ForwardedHeadersSettings settings = ForwardedHeadersSettings.Initialize(configuration);

    Assert.Equal(2, settings.ForwardLimit);
    Assert.Equal("10.0.0.10", Assert.Single(settings.KnownProxies));
    Assert.Equal("10.0.0.0/8", Assert.Single(settings.KnownNetworks));
  }

  [Fact(DisplayName = "Apply: it should keep loopback trust and add configured proxies and networks.")]
  public void Given_ConfiguredTrust_When_Apply_Then_LoopbackAndConfiguredEntries()
  {
    ForwardedHeadersSettings settings = new()
    {
      ForwardLimit = 2,
      KnownProxies = ["10.0.0.10"],
      KnownNetworks = ["10.0.0.0/8"]
    };
    ForwardedHeadersOptions options = new();

    settings.Apply(options);

    Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
    Assert.Equal(2, options.ForwardLimit);
    Assert.Contains(IPAddress.IPv6Loopback, options.KnownProxies);
    Assert.Contains(IPAddress.Parse("10.0.0.10"), options.KnownProxies);
    Assert.Contains(IPAddress.Parse("10.0.0.10").MapToIPv6(), options.KnownProxies);
    Assert.Contains(options.KnownIPNetworks, network => network.Equals(System.Net.IPNetwork.Parse("127.0.0.0/8")));
    Assert.Contains(options.KnownIPNetworks, network => network.Equals(System.Net.IPNetwork.Parse("10.0.0.0/8")));
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when ForwardLimit is not positive.")]
  [InlineData("0")]
  [InlineData("-1")]
  public void Given_InvalidForwardLimit_When_Initialize_Then_ValidationException(string forwardLimit)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ForwardedHeaders:ForwardLimit"] = forwardLimit
      })
      .Build();

    Assert.Throws<ValidationException>(() => ForwardedHeadersSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when a known proxy is invalid.")]
  public void Given_InvalidKnownProxy_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ForwardedHeaders:ForwardLimit"] = "1",
        ["ForwardedHeaders:KnownProxies:0"] = "not-an-ip"
      })
      .Build();

    ValidationException exception = Assert.Throws<ValidationException>(() => ForwardedHeadersSettings.Initialize(configuration));
    Assert.Contains(exception.Errors, error => error.ErrorCode == "KnownProxyValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when a known network is invalid.")]
  public void Given_InvalidKnownNetwork_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ForwardedHeaders:ForwardLimit"] = "1",
        ["ForwardedHeaders:KnownNetworks:0"] = "10.0.0.1"
      })
      .Build();

    ValidationException exception = Assert.Throws<ValidationException>(() => ForwardedHeadersSettings.Initialize(configuration));
    Assert.Contains(exception.Errors, error => error.ErrorCode == "KnownNetworkValidator");
  }
}

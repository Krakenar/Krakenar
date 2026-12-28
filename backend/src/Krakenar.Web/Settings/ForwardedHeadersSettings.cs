using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using System.Net.Sockets;

namespace Krakenar.Web.Settings;

internal sealed record ForwardedHeadersSettings
{
  private const string SectionKey = "ForwardedHeaders";

  public int ForwardLimit { get; set; } = 1;
  public string[] KnownProxies { get; set; } = [];
  public string[] KnownNetworks { get; set; } = [];

  public static ForwardedHeadersSettings Initialize(IConfiguration? configuration = null)
  {
    ForwardedHeadersSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(ForwardedHeadersOptions options)
  {
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = ForwardLimit;

    foreach (string proxy in KnownProxies)
    {
      IPAddress address = IPAddress.Parse(proxy);
      AddProxy(options, address);
      if (address.AddressFamily == AddressFamily.InterNetwork)
      {
        AddProxy(options, address.MapToIPv6());
      }
    }

    foreach (string network in KnownNetworks)
    {
      System.Net.IPNetwork parsed = System.Net.IPNetwork.Parse(network);
      if (!options.KnownIPNetworks.Contains(parsed))
      {
        options.KnownIPNetworks.Add(parsed);
      }
    }
  }

  private static void AddProxy(ForwardedHeadersOptions options, IPAddress address)
  {
    if (!options.KnownProxies.Contains(address))
    {
      options.KnownProxies.Add(address);
    }
  }

  private sealed class Validator : AbstractValidator<ForwardedHeadersSettings>
  {
    public Validator()
    {
      RuleFor(x => x.ForwardLimit).GreaterThan(0);
      RuleForEach(x => x.KnownProxies).Must(BeValidProxy)
        .WithErrorCode("KnownProxyValidator")
        .WithMessage("Known proxies must be valid IP addresses.");
      RuleForEach(x => x.KnownNetworks).Must(BeValidNetwork)
        .WithErrorCode("KnownNetworkValidator")
        .WithMessage("Known networks must use CIDR notation.");
    }

    private static bool BeValidProxy(string proxy) => IPAddress.TryParse(proxy, out _);
    private static bool BeValidNetwork(string network) => System.Net.IPNetwork.TryParse(network, out _);
  }
}

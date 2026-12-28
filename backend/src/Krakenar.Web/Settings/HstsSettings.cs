using FluentValidation;
using Microsoft.AspNetCore.HttpsPolicy;

namespace Krakenar.Web.Settings;

internal sealed record HstsSettings
{
  private const string SectionKey = "Hsts";

  public bool Enabled { get; set; } = true;
  public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(30);
  public bool IncludeSubDomains { get; set; }
  public bool Preload { get; set; }
  public string[] ExcludedHosts { get; set; } = [];

  public static HstsSettings Initialize(IConfiguration? configuration = null)
  {
    HstsSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(HstsOptions options)
  {
    options.MaxAge = MaxAge;
    options.IncludeSubDomains = IncludeSubDomains;
    options.Preload = Preload;
    foreach (string host in ExcludedHosts)
    {
      if (!options.ExcludedHosts.Contains(host))
      {
        options.ExcludedHosts.Add(host);
      }
    }
  }

  private sealed class Validator : AbstractValidator<HstsSettings>
  {
    public Validator()
    {
      RuleFor(x => x.MaxAge).GreaterThan(TimeSpan.Zero);
      RuleForEach(x => x.ExcludedHosts).NotEmpty();
    }
  }
}

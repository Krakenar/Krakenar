using FluentValidation;
using Logitar;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Krakenar.Web.Settings;

internal sealed record RequestLimitSettings
{
  private const string SectionKey = "RequestLimits";

  public int BodySize { get; set; }

  public static RequestLimitSettings Initialize(IConfiguration? configuration = null)
  {
    RequestLimitSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.BodySize = EnvironmentHelper.GetInt32("REQUEST_LIMITS_BODY_SIZE", settings.BodySize);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(FormOptions options)
  {
    options.MultipartBodyLengthLimit = BodySize;
    options.ValueLengthLimit = BodySize;
  }
  public void Apply(IISServerOptions options)
  {
    options.MaxRequestBodySize = BodySize;
  }
  public void Apply(KestrelServerOptions options)
  {
    options.Limits.MaxRequestBodySize = BodySize;
  }
  public void Apply(MvcOptions options)
  {
    options.Filters.Add(new RequestSizeLimitAttribute(BodySize));
  }

  private sealed class Validator : AbstractValidator<RequestLimitSettings>
  {
    public Validator()
    {
      RuleFor(x => x.BodySize).InclusiveBetween(1024, 1024 * 1024 * 1024); // NOTE(fpion): between 1 KB and 1 GB.
    }
  }
}

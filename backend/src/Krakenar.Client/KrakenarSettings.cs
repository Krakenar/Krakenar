using FluentValidation;
using Krakenar.Client.Validators;
using Krakenar.Contracts;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Client;

public sealed record KrakenarSettings
{
  private const string SectionKey = "Krakenar";

  public string? BaseUrl { get; set; }

  public string? ApiKey { set; get; }
  public Credentials? Basic { get; set; }
  public string? Bearer { get; set; }

  public string? Realm { get; set; }
  public string? Subject { get; set; }

  public static KrakenarSettings Initialize(IConfiguration? configuration = null)
  {
    KrakenarSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.BaseUrl = EnvironmentHelper.TryGetString("KRAKENAR_BASE_URL") ?? settings.BaseUrl;

    settings.ApiKey = EnvironmentHelper.TryGetString("KRAKENAR_API_KEY") ?? settings.ApiKey;

    string? username = EnvironmentHelper.TryGetString("KRAKENAR_BASIC_USERNAME") ?? settings.Basic?.Username.CleanTrim();
    string? password = EnvironmentHelper.TryGetString("KRAKENAR_BASIC_PASSWORD") ?? settings.Basic?.Password.CleanTrim();
    if (username is not null && password is not null)
    {
      settings.Basic = new Credentials(username, password);
    }

    settings.Bearer = EnvironmentHelper.TryGetString("KRAKENAR_BEARER_TOKEN") ?? settings.Bearer;

    settings.Realm = EnvironmentHelper.TryGetString("KRAKENAR_REALM") ?? settings.Realm;
    settings.Subject = EnvironmentHelper.TryGetString("KRAKENAR_SUBJECT") ?? settings.Subject;

    settings.Validate();

    return settings;
  }

  public void Validate() => new Validator().ValidateAndThrow(this);

  private sealed class Validator : AbstractValidator<KrakenarSettings>
  {
    public Validator()
    {
      When(x => !string.IsNullOrWhiteSpace(x.BaseUrl), () => RuleFor(x => x.BaseUrl!).Must(BeAValidUri)
        .WithErrorCode("UrlValidator")
        .WithMessage("'{PropertyName}' must be a valid absolute Uniform Resource Locator (URL) using one of the following schemes: http, https."));

      When(x => x.Basic is not null, () => RuleFor(x => x.Basic!).SetValidator(new CredentialsValidator()));
      RuleFor(x => x).Must(HaveAtMostOneAuthenticationMethod)
        .WithErrorCode("AuthenticationMethodValidator")
        .WithMessage("Only one authentication method may be specified.");
    }

    private static bool BeAValidUri(string value)
    {
      try
      {
        Uri uri = new(value, UriKind.Absolute);
        return uri.Scheme == "http" || uri.Scheme == "https";
      }
      catch (Exception)
      {
        return false;
      }
    }

    private static bool HaveAtMostOneAuthenticationMethod(KrakenarSettings settings)
    {
      int count = 0;
      if (settings.ApiKey is not null)
      {
        count++;
      }
      if (settings.Basic is not null)
      {
        count++;
      }
      if (settings.Bearer is not null)
      {
        count++;
      }
      return count <= 1;
    }
  }
}

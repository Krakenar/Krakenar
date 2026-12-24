using FluentValidation;
using Krakenar.Client.Validators;
using Krakenar.Contracts;

namespace Krakenar.Client;

internal static class ClientExtensions
{
  public static void Apply(this HttpClient client, KrakenarSettings settings)
  {
    settings.Validate();

    if (!string.IsNullOrWhiteSpace(settings.BaseUrl))
    {
      client.BaseAddress = new Uri(settings.BaseUrl.Trim(), UriKind.Absolute);
    }

    if (!string.IsNullOrWhiteSpace(settings.ApiKey))
    {
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, settings.ApiKey.Trim());
    }
    if (settings.Basic is not null)
    {
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(Schemes.Basic, settings.Basic.Encode());
    }
    if (!string.IsNullOrWhiteSpace(settings.Bearer))
    {
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, settings.Bearer.Trim());
    }

    if (!string.IsNullOrWhiteSpace(settings.Realm))
    {
      client.DefaultRequestHeaders.Add(Headers.Realm, settings.Realm.Trim());
    }
    if (!string.IsNullOrWhiteSpace(settings.Subject))
    {
      client.DefaultRequestHeaders.Add(Headers.Subject, settings.Subject.Trim());
    }
  }

  public static void Apply(this HttpRequestMessage request, IRequestOptions options)
  {
    new RequestOptionsValidator().ValidateAndThrow(options);

    if (!string.IsNullOrWhiteSpace(options.ApiKey))
    {
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, options.ApiKey.Trim());
    }
    if (options.Basic is not null)
    {
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, options.Basic.Encode());
    }
    if (!string.IsNullOrWhiteSpace(options.Bearer))
    {
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, options.Bearer.Trim());
    }

    if (!string.IsNullOrWhiteSpace(options.Realm))
    {
      request.Headers.Add(Headers.Realm, options.Realm.Trim());
    }
    if (!string.IsNullOrWhiteSpace(options.Subject))
    {
      request.Headers.Add(Headers.Subject, options.Subject.Trim());
    }
  }
}

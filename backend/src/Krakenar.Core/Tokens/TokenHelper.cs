using Krakenar.Contracts.Realms;

namespace Krakenar.Core.Tokens;

public static class TokenHelper
{
  public static string ResolveAudience(string? audience, RealmDto? realm, string baseUrl)
  {
    if (!string.IsNullOrWhiteSpace(audience))
    {
      return FormatAudienceOrIssuer(audience.Trim(), realm, baseUrl);
    }
    else if (realm is not null)
    {
      return realm.Url ?? realm.UniqueSlug;
    }

    return baseUrl;
  }

  public static string ResolveIssuer(string? issuer, RealmDto? realm, string baseUrl)
  {
    if (!string.IsNullOrWhiteSpace(issuer))
    {
      return FormatAudienceOrIssuer(issuer.Trim(), realm, baseUrl);
    }
    else if (realm is not null)
    {
      return FormatAudienceOrIssuer("{BaseUrl}/app/realms/{UniqueSlug}", realm, baseUrl);
    }

    return baseUrl;
  }

  private static string FormatAudienceOrIssuer(string format, RealmDto? realm, string baseUrl)
  {
    if (realm is not null)
    {
      format = format
        .Replace("{Id}", realm.Id.ToString())
        .Replace("{UniqueSlug}", realm.UniqueSlug)
        .Replace("{Url}", realm.Url);
    }

    return format.Replace("{BaseUrl}", baseUrl);
  }
}

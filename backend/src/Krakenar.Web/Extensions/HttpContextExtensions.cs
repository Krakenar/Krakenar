using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Users;
using Krakenar.Web.Settings;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Extensions;

public static class HttpContextExtensions
{
  private const string SessionIdKey = "SessionId";

  private static readonly object _apiKeyKey = new();
  private static readonly object _realmKey = new();
  private static readonly object _realmRowIdKey = new();
  private static readonly object _sessionKey = new();
  private static readonly object _signingKeyKey = new();
  private static readonly object _subjectKey = new();
  private static readonly object _timestampKey = new();
  private static readonly object _userKey = new();

  private static readonly string[] _additionalInformationHeaders =
  [
    HeaderNames.UserAgent,
    Headers.SecureClientHintUserAgent,
    Headers.SecureClientHintUserAgentMobile,
    Headers.SecureClientHintUserAgentPlatform
  ];

  public static IReadOnlyDictionary<string, string> GetSessionCustomAttributes(this HttpContext context)
  {
    Dictionary<string, string> customAttributes = new(capacity: 2)
    {
      ["AdditionalInformation"] = context.GetAdditionalInformation()
    };

    string? ipAddress = context.Connection.RemoteIpAddress?.ToString();
    if (ipAddress is not null)
    {
      customAttributes["IpAddress"] = ipAddress;
    }

    return customAttributes.AsReadOnly();
  }
  public static string GetAdditionalInformation(this HttpContext context)
  {
    Dictionary<string, string> additionalInformation = new(capacity: _additionalInformationHeaders.Length);
    foreach (string header in _additionalInformationHeaders)
    {
      string value = context.Request.Headers[header].ToString();
      if (!string.IsNullOrWhiteSpace(value))
      {
        additionalInformation[header] = Sanitize(value);
      }
    }

    return JsonSerializer.Serialize(additionalInformation);
  }
  private static string Sanitize(string value)
  {
    value = value.Trim();
    return value.Length >= 2 && value[0] == '"' && value[^1] == '"' && !value[1..^1].Contains('"') ? value[1..^1] : value;
  }

  public static ApiKeyDto? GetApiKey(this HttpContext context) => context.GetItem<ApiKeyDto>(_apiKeyKey);
  public static RealmDto? GetRealm(this HttpContext context) => context.GetItem<RealmDto>(_realmKey);
  public static int? GetRealmRowId(this HttpContext context) => context.GetItem<int?>(_realmRowIdKey);
  public static SessionDto? GetSession(this HttpContext context) => context.GetItem<SessionDto>(_sessionKey);
  public static string? GetSigningKey(this HttpContext context) => context.GetItem<string>(_signingKeyKey);
  public static UserDto? GetSubject(this HttpContext context) => context.GetItem<UserDto>(_subjectKey);
  public static DateTime GetTimestamp(this HttpContext context)
  {
    DateTime? timestamp = context.GetItem<DateTime?>(_timestampKey);
    if (!timestamp.HasValue)
    {
      timestamp = DateTime.UtcNow;
      context.SetItem(_timestampKey, timestamp);
    }
    return timestamp.Value;
  }
  public static UserDto? GetUser(this HttpContext context) => context.GetItem<UserDto>(_userKey);
  private static T? GetItem<T>(this HttpContext context, object key) => context.Items.TryGetValue(key, out object? value) ? (T?)value : default;

  public static void SetApiKey(this HttpContext context, ApiKeyDto? apiKey) => context.SetItem(_apiKeyKey, apiKey);
  public static void SetRealm(this HttpContext context, RealmDto? realm) => context.SetItem(_realmKey, realm);
  public static void SetRealmRowId(this HttpContext context, int? realmRowId) => context.SetItem(_realmRowIdKey, realmRowId);
  public static void SetSession(this HttpContext context, SessionDto? session) => context.SetItem(_sessionKey, session);
  public static void SetSigningKey(this HttpContext context, string? signingKey) => context.SetItem(_signingKeyKey, signingKey);
  public static void SetSubject(this HttpContext context, UserDto? user) => context.SetItem(_subjectKey, user);
  public static void SetUser(this HttpContext context, UserDto? user) => context.SetItem(_userKey, user);
  private static void SetItem(this HttpContext context, object key, object? value)
  {
    if (value is null)
    {
      context.Items.Remove(key);
    }
    else
    {
      context.Items[key] = value;
    }
  }

  public static Guid? GetSessionId(this HttpContext context)
  {
    byte[]? bytes = context.Session.Get(SessionIdKey);
    return bytes is null ? null : new Guid(bytes);
  }
  public static void SignIn(this HttpContext context, SessionDto session)
  {
    context.Session.Set(SessionIdKey, session.Id.ToByteArray());

    if (session.RefreshToken is null)
    {
      context.Response.Cookies.Delete(Cookies.RefreshToken);
    }
    else
    {
      CookiesSettings cookiesSettings = context.RequestServices.GetRequiredService<CookiesSettings>();
      CookieOptions options = new()
      {
        HttpOnly = cookiesSettings.RefreshToken.HttpOnly,
        MaxAge = cookiesSettings.RefreshToken.MaxAge,
        SameSite = cookiesSettings.RefreshToken.SameSite,
        Secure = cookiesSettings.RefreshToken.Secure
      };
      context.Response.Cookies.Append(Cookies.RefreshToken, session.RefreshToken, options);
    }

    context.SetSession(session);
    context.SetUser(session.User);
  }
  public static void SignOut(this HttpContext context)
  {
    context.Session.Remove(SessionIdKey);

    context.Response.Cookies.Delete(Cookies.RefreshToken);

    context.SetSession(null);
    context.SetUser(null);
  }
}

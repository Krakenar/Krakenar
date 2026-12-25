using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;

namespace Krakenar.Web;

internal sealed class HttpApplicationContext : IApplicationContext
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IHttpContextAccessor _httpContextAccessor;
  private readonly PasswordSettings _passwordSettings;
  private readonly TokenSettings _tokenSettings;
  private readonly UniqueNameSettings _uniqueNameSettings;

  public HttpApplicationContext(
    IEncryptionManager encryptionManager,
    IHttpContextAccessor httpContextAccessor,
    PasswordSettings passwordSettings,
    TokenSettings tokenSettings,
    UniqueNameSettings uniqueNameSettings)
  {
    _encryptionManager = encryptionManager;
    _httpContextAccessor = httpContextAccessor;
    _passwordSettings = passwordSettings;
    _tokenSettings = tokenSettings;
    _uniqueNameSettings = uniqueNameSettings;
  }

  public ActingParty Party
  {
    get
    {
      ActorId principal = ActorId.System;
      UserId? subject = null;

      HttpContext? context = _httpContextAccessor.HttpContext;
      if (context is not null)
      {
        ApiKeyDto? apiKey = context.GetApiKey();
        UserDto? user = context.GetUser();
        if (apiKey is not null && user is not null)
        {
          throw new InvalidOperationException("Only one principal may be authenticated.");
        }
        else if (apiKey is not null)
        {
          principal = new ActorId(ActorType.ApiKey, apiKey.Id, GetRealmId(apiKey.Realm));
        }
        else if (user is not null)
        {
          principal = new ActorId(ActorType.User, user.Id, GetRealmId(user.Realm));
        }

        UserDto? subjectUser = context.GetSubject();
        if (subjectUser is not null)
        {
          subject = new UserId(GetRealmId(subjectUser.Realm), subjectUser.Id);
        }
      }

      return new ActingParty(principal, subject);
    }
  }
  public DateTime Timestamp => _httpContextAccessor.HttpContext?.GetTimestamp() ?? DateTime.Now;

  public RealmId? RealmId => GetRealmId(GetRealm());
  public int? RealmRowId => _httpContextAccessor.HttpContext?.GetRealmRowId();
  public SigningKey SigningKey
  {
    get
    {
      string? secret = _httpContextAccessor.HttpContext?.GetSigningKey();
      if (string.IsNullOrWhiteSpace(secret))
      {
        secret = _tokenSettings.SigningKey;
      }
      else
      {
        secret = _encryptionManager.Decrypt(secret);
      }
      return new SigningKey(secret);
    }
  }
  public IUniqueNameSettings UniqueNameSettings => (IUniqueNameSettings?)GetRealm()?.UniqueNameSettings ?? _uniqueNameSettings;
  public IPasswordSettings PasswordSettings => (IPasswordSettings?)GetRealm()?.PasswordSettings ?? _passwordSettings;
  public bool RequireUniqueEmail => GetRealm()?.RequireUniqueEmail ?? false;
  public bool RequireConfirmedAccount => GetRealm()?.RequireConfirmedAccount ?? false;

  private static RealmId? GetRealmId(RealmDto? realm) => realm is null ? null : new(realm.Id);
  private RealmDto? GetRealm() => _httpContextAccessor.HttpContext?.GetRealm();
}

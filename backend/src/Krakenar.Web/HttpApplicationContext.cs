using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

internal sealed class HttpApplicationContext : IApplicationContext
{
  private readonly IHttpContextAccessor _httpContextAccessor;
  private readonly PasswordSettings _passwordSettings;
  private readonly TokenSettings _tokenSettings;
  private readonly UniqueNameSettings _uniqueNameSettings;

  private HttpContext Context => _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("The HttpContext is required.");

  public HttpApplicationContext(
    IHttpContextAccessor httpContextAccessor,
    IOptions<PasswordSettings> passwordSettings,
    IOptions<TokenSettings> tokenSettings,
    IOptions<UniqueNameSettings> uniqueNameSettings)
  {
    _httpContextAccessor = httpContextAccessor;
    _passwordSettings = passwordSettings.Value;
    _tokenSettings = tokenSettings.Value;
    _uniqueNameSettings = uniqueNameSettings.Value;
  }

  public ActingParty Party
  {
    get
    {
      ActorId principal = ActorId.System;

      ApiKeyDto? apiKey = Context.GetApiKey();
      if (apiKey is not null)
      {
        principal = new ActorId(ActorType.ApiKey, apiKey.Id, GetRealmId(apiKey.Realm));
      }

      UserDto? user = Context.GetUser();
      if (user is not null)
      {
        principal = new ActorId(ActorType.User, user.Id, GetRealmId(user.Realm));
      }

      UserDto? subject = Context.GetSubject();
      UserId? subjectId = subject is null ? null : new(GetRealmId(subject.Realm), subject.Id);

      return new ActingParty(principal, subjectId);
    }
  }
  public DateTime Timestamp => DateTime.Now;

  public RealmId? RealmId
  {
    get
    {
      RealmDto? realm = Context.GetRealm();
      return realm is null ? null : new RealmId(realm.Id);
    }
  }
  public int? RealmRowId => Context.GetRealmRowId();
  public SigningKey SigningKey => new(Context.GetSigningKey() ?? _tokenSettings.SigningKey);
  public IUniqueNameSettings UniqueNameSettings => (IUniqueNameSettings?)Context.GetRealm()?.UniqueNameSettings ?? _uniqueNameSettings;
  public IPasswordSettings PasswordSettings => (IPasswordSettings?)Context.GetRealm()?.PasswordSettings ?? _passwordSettings;
  public bool RequireUniqueEmail => Context.GetRealm()?.RequireUniqueEmail ?? false;
  public bool RequireConfirmedAccount => Context.GetRealm()?.RequireConfirmedAccount ?? false;

  private static RealmId? GetRealmId(RealmDto? realm) => realm is null ? null : new(realm.Id);
}

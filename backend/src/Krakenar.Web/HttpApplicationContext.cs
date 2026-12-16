using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.Web.Extensions;

namespace Krakenar.Web;

internal sealed class HttpApplicationContext : IApplicationContext
{
  private readonly IHttpContextAccessor _httpContextAccessor;
  private HttpContext Context => _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("The HttpContext is required.");

  public HttpApplicationContext(IHttpContextAccessor httpContextAccessor)
  {
    _httpContextAccessor = httpContextAccessor;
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
  public int? RealmRowId => throw new NotImplementedException(); // TODO(fpion): implement
  public SigningKey SigningKey => throw new NotImplementedException(); // TODO(fpion): implement
  public IUniqueNameSettings UniqueNameSettings => Context.GetRealm()?.UniqueNameSettings ?? throw new NotImplementedException(); // TODO(fpion): implement
  public IPasswordSettings PasswordSettings => Context.GetRealm()?.PasswordSettings ?? throw new NotImplementedException(); // TODO(fpion): implement
  public bool RequireUniqueEmail => Context.GetRealm()?.RequireUniqueEmail ?? false;
  public bool RequireConfirmedAccount => Context.GetRealm()?.RequireConfirmedAccount ?? false;

  private static RealmId? GetRealmId(RealmDto? realm) => realm is null ? null : new(realm.Id);
}

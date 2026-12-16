using Krakenar.Contracts.Settings;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Tokens;

namespace Krakenar.Web;

internal sealed class HttpApplicationContext : IApplicationContext
{
  public ActingParty Party => throw new NotImplementedException(); // TODO(fpion): implement
  public DateTime Timestamp => DateTime.Now;

  public RealmId? RealmId => throw new NotImplementedException(); // TODO(fpion): implement
  public int? RealmRowId => throw new NotImplementedException(); // TODO(fpion): implement
  public SigningKey SigningKey => throw new NotImplementedException(); // TODO(fpion): implement
  public IUniqueNameSettings UniqueNameSettings => throw new NotImplementedException(); // TODO(fpion): implement
  public IPasswordSettings PasswordSettings => throw new NotImplementedException(); // TODO(fpion): implement
  public bool RequireUniqueEmail => throw new NotImplementedException(); // TODO(fpion): implement
  public bool RequireConfirmedAccount => throw new NotImplementedException(); // TODO(fpion): implement
}

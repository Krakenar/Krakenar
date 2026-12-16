using Krakenar.Contracts.Roles;
using Krakenar.Web.Models.Search;

namespace Krakenar.Web.Models.Role;

public sealed record SearchRolesParameters : SearchParameters
{
  public SearchRolesPayload ToPayload()
  {
    SearchRolesPayload payload = new();
    Fill(payload);
    return payload;
  }
}

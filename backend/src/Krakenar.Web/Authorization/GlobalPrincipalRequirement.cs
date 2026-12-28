using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Users;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authorization;

namespace Krakenar.Web.Authorization;

internal static class GlobalPrincipalRequirement
{
  public static bool IsSatisfied(AuthorizationHandlerContext context)
  {
    if (context.Resource is not HttpContext httpContext)
    {
      return false;
    }

    UserDto? user = httpContext.GetUser();
    ApiKeyDto? apiKey = httpContext.GetApiKey();
    if (user is not null && apiKey is not null)
    {
      return false;
    }
    if (user is not null)
    {
      return user.Realm is null;
    }
    if (apiKey is not null)
    {
      return apiKey.Realm is null;
    }
    return false;
  }
}

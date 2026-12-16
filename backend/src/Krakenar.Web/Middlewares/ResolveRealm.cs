using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Primitives;

namespace Krakenar.Web.Middlewares;

public sealed class ResolveRealm
{
  private readonly RequestDelegate _next;
  private readonly ProblemDetailsFactory _problemDetailsFactory;
  private readonly IProblemDetailsService _problemDetailsService;

  public ResolveRealm(RequestDelegate next, ProblemDetailsFactory problemDetailsFactory, IProblemDetailsService problemDetailsService)
  {
    _next = next;
    _problemDetailsFactory = problemDetailsFactory;
    _problemDetailsService = problemDetailsService;
  }

  public async Task InvokeAsync(HttpContext context, IRealmService realmService)
  {
    if (context.User.Identity is not null
      && context.User.Identity.IsAuthenticated
      && context.Request.Headers.TryGetValue(Headers.Realm, out StringValues values))
    {
      IReadOnlyCollection<string> sanitized = values.Sanitize();
      if (sanitized.Count > 1)
      {
        Error error = new(code: "InvalidRealmHeader", message: "Only one realm header value is expected, but multiple were specified.");
        error.Data["Header"] = Headers.Realm;
        error.Data["SanitizedCount"] = sanitized.Count;
        error.Data["TotalCount"] = values.Count;
        await WriteResponseAsync(context, StatusCodes.Status400BadRequest, error);
        return;
      }
      else if (sanitized.Count == 1)
      {
        string value = sanitized.Single();
        bool parsed = Guid.TryParse(value, out Guid id);
        RealmDto? realm = await realmService.ReadAsync(parsed ? id : null, value);
        if (realm is null)
        {
          Error error = new(code: "RealmNotFound", message: "The specified realm could not be found.");
          error.Data["Realm"] = value;
          error.Data["Header"] = Headers.Realm;
          await WriteResponseAsync(context, StatusCodes.Status404NotFound, error);
          return;
        }

        context.SetRealm(realm);
      }
    }

    await _next(context);
  }

  protected virtual async Task WriteResponseAsync(HttpContext httpContext, int statusCode, Error error)
  {
    ProblemDetails problemDetails = _problemDetailsFactory.CreateProblemDetails(httpContext, statusCode, error);

    httpContext.Response.StatusCode = statusCode;
    ProblemDetailsContext context = new()
    {
      HttpContext = httpContext,
      ProblemDetails = problemDetails
    };
    _ = await _problemDetailsService.TryWriteAsync(context);
  }
}

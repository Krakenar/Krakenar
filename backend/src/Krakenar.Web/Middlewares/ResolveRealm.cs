using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Realms;
using Krakenar.Web.Extensions;
using Microsoft.Extensions.Primitives;

namespace Krakenar.Web.Middlewares;

public sealed class ResolveRealm
{
  private readonly RequestDelegate _next;

  public ResolveRealm(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context, IRealmQuerier realmQuerier)
  {
    if (context.Request.Headers.TryGetValue(Headers.Realm, out StringValues values))
    {
      if (values.Count > 1)
      {
        ValidationFailure failure = CreateFailure(values);
        failure.ErrorMessage = "At most one realm header value is expected, but multiple were specified.";
        throw new ValidationException([failure]);
      }

      string? value = values.SingleOrDefault();
      if (string.IsNullOrWhiteSpace(value) || value.Length > Slug.MaximumLength) // TODO(fpion): refactor
      {
        ValidationFailure failure = CreateFailure(value);
        failure.ErrorMessage = "The realm header value is not valid.";
        throw new ValidationException([failure]);
      }

      ResolvedRealm realm = await realmQuerier.ResolveAsync(value, context.RequestAborted)
        ?? throw new EntityNotFoundException(realmId: null, Realm.EntityType, value, Headers.Realm);

      context.SetRealm(realm.Value);
      context.SetRealmRowId(realm.RowId);
      context.SetSigningKey(realm.SigningKey);
    }

    await _next(context);
  }

  private static ValidationFailure CreateFailure(object? attemptedValue) => new()
  {
    AttemptedValue = attemptedValue,
    ErrorCode = "InvalidRealmHeader",
    PropertyName = Headers.Realm
  };
}

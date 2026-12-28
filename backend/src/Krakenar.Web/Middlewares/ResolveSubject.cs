using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users;
using Krakenar.Web.Extensions;
using Microsoft.Extensions.Primitives;

namespace Krakenar.Web.Middlewares;

public sealed class ResolveSubject
{
  private readonly RequestDelegate _next;

  public ResolveSubject(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context, IApplicationContext applicationContext, IUserService userService)
  {
    if (context.Request.Headers.TryGetValue(Headers.Subject, out StringValues values))
    {
      if (context.User.Identity is null || !context.User.Identity.IsAuthenticated)
      {
        throw new PermissionDeniedException(applicationContext.Party, "ImpersonateUser", entity: null, applicationContext.RealmId);
      }

      if (values.Count > 1)
      {
        ValidationFailure failure = CreateFailure(values);
        failure.ErrorMessage = "At most one subject header value is expected, but multiple were specified.";
        throw new FluentValidation.ValidationException([failure]);
      }

      string? value = values.SingleOrDefault();
      Validate(value);

      bool parsed = Guid.TryParse(value, out Guid id);
      int index = value!.IndexOf(':');
      CustomIdentifierDto? customIdentifier = index < 0 ? null : new(value[..index], value[(index + 1)..]);
      UserDto user = await userService.ReadAsync(parsed ? id : null, value, customIdentifier)
        ?? throw new EntityNotFoundException(applicationContext.RealmId, User.EntityType, value, Headers.Subject);

      context.SetSubject(user);
    }

    await _next(context);
  }

  private static ValidationFailure CreateFailure(object? attemptedValue) => new()
  {
    AttemptedValue = attemptedValue,
    ErrorCode = "InvalidSubjectHeader",
    PropertyName = Headers.Subject
  };

  private static void Validate(string? value)
  {
    bool isValid = false;

    if (!string.IsNullOrWhiteSpace(value))
    {
      int index = value.IndexOf(':');
      if (index < 0)
      {
        isValid = value.Length <= UniqueName.MaximumLength;
      }
      else
      {
        string identifierKey = value[..index];
        string identifierValue = value[(index + 1)..];
        isValid = identifierKey.Length <= Identifier.MaximumLength && identifierValue.Length <= CustomIdentifierValue.MaximumLength;
      }
    }

    if (!isValid)
    {
      ValidationFailure failure = CreateFailure(value);
      failure.ErrorMessage = "The subject header value is not valid.";
      throw new FluentValidation.ValidationException([failure]);
    }
  }
}
